using System.Text.Json;
using MongoDB.Driver;
using WeatherAppApi.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace WeatherAppApi.Services;

public class WeatherService(IHttpClientFactory httpClientFactory, IMongoDatabase database, IConfiguration configuration, ILogger<WeatherService> logger) : IWeatherService
{
    private readonly IMongoCollection<SearchHistory> _searchHistory = database.GetCollection<SearchHistory>("SearchHistory");
    private readonly string unsplashAccessKey = configuration.GetSection("Unsplash:AccessKey").Value
        ?? throw new ArgumentNullException(nameof(configuration), "Unsplash:AccessKey is missing in configuration");
    private readonly string unsplashBaseUrl = configuration.GetSection("Unsplash:BaseUrl").Value
        ?? throw new ArgumentNullException(nameof(configuration), "Unsplash:BaseUrl is missing in configuration");
    private readonly string openWeatherApiKey = configuration.GetSection("OpenWeatherMap:ApiKey").Value
        ?? throw new ArgumentNullException(nameof(configuration), "OpenWeatherMap:ApiKey is missing in configuration");
    private readonly string openWeatherBaseUrl = configuration.GetSection("OpenWeatherMap:BaseUrl").Value
        ?? throw new ArgumentNullException(nameof(configuration), "OpenWeatherMap:BaseUrl is missing in configuration");
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly ILogger<WeatherService> _logger = logger;
    private bool _isLoggerInitialized; // Flag to ensure logging happens only once

    private void LogInitialization()
    {
        if (!_isLoggerInitialized)
        {
            _logger.LogInformation("WeatherService initialized with MongoDB collection: {CollectionName}", _searchHistory.CollectionNamespace);
            _isLoggerInitialized = true;
        }
    }

    public async Task<WeatherResponse> GetWeatherAsync(string location)
    {
        LogInitialization(); // Log on first use

        var client = _httpClientFactory.CreateClient();
        var weather = new WeatherResponse { Forecast = [] };

        try
        {
            // Current weather
            _logger.LogInformation("Fetching current weather for {Location}", location);
            var weatherResponse = await client.GetAsync($"{openWeatherBaseUrl}?q={location}&appid={openWeatherApiKey}&units=metric");
            if (!weatherResponse.IsSuccessStatusCode)
            {
                _logger.LogError("Failed to fetch weather data for {Location}: {Reason}", location, weatherResponse.ReasonPhrase);
                throw new Exception($"Unable to fetch weather data: {weatherResponse.ReasonPhrase}");
            }

            var weatherJson = await weatherResponse.Content.ReadAsStringAsync();
            var weatherDoc = JsonDocument.Parse(weatherJson);
            weather.City = weatherDoc.RootElement.GetProperty("name").GetString()!;
            weather.Country = weatherDoc.RootElement.GetProperty("sys").GetProperty("country").GetString()!;
            weather.Temperature = weatherDoc.RootElement.GetProperty("main").GetProperty("temp").GetDouble();
            weather.Description = weatherDoc.RootElement.GetProperty("weather")[0].GetProperty("description").GetString()!;
            weather.Humidity = weatherDoc.RootElement.GetProperty("main").GetProperty("humidity").GetDouble();
            weather.WindSpeed = weatherDoc.RootElement.GetProperty("wind").GetProperty("speed").GetDouble();
            weather.Icon = weatherDoc.RootElement.GetProperty("weather")[0].GetProperty("icon").GetString()!;

            // Fetch weather background image for current weather
            var weatherCondition = weatherDoc.RootElement.GetProperty("weather")[0].GetProperty("main").GetString()!.ToLower();
            var unsplashQuery = weatherCondition switch
            {
                "clear" => "clear sky",
                "clouds" => "cloudy sky",
                "rain" => "rainy weather",
                "snow" => "snowy weather",
                "thunderstorm" => "stormy weather",
                _ => "weather"
            };
            var weatherUnsplashResponse = await client.GetAsync($"{unsplashBaseUrl}?query={unsplashQuery}&per_page=1&w=1920&h=1080&client_id={unsplashAccessKey}");
            if (weatherUnsplashResponse.IsSuccessStatusCode)
            {
                var weatherUnsplashJson = await weatherUnsplashResponse.Content.ReadAsStringAsync();
                var weatherUnsplashDoc = JsonDocument.Parse(weatherUnsplashJson);
                weather.WeatherBackgroundUrl = weatherUnsplashDoc.RootElement.GetProperty("results")[0].GetProperty("urls").GetProperty("regular").GetString()!;
            }
            else
            {
                _logger.LogWarning("Failed to fetch weather background for {Condition}: {Reason}", unsplashQuery, weatherUnsplashResponse.ReasonPhrase);
                weather.WeatherBackgroundUrl = "https://source.unsplash.com/1920x1080/?weather";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching current weather for {Location}", location);
            throw new Exception($"Error fetching current weather: {ex.Message}");
        }

        // Forecast
        try
        {
            _logger.LogInformation("Fetching forecast for {Location}", location);
            var forecastResponse = await client.GetAsync($"http://api.openweathermap.org/data/2.5/forecast?q={location}&appid={openWeatherApiKey}&units=metric");
            if (forecastResponse.IsSuccessStatusCode)
            {
                var forecastJson = await forecastResponse.Content.ReadAsStringAsync();
                var forecastDoc = JsonDocument.Parse(forecastJson);
                weather.Forecast = forecastDoc.RootElement.GetProperty("list").EnumerateArray()
                    .Select(item =>
                    {
                        var forecastCondition = item.GetProperty("weather")[0].GetProperty("main").GetString()!.ToLower();
                        var forecastQuery = forecastCondition switch
                        {
                            "clear" => "clear sky",
                            "clouds" => "cloudy sky",
                            "rain" => "rainy weather",
                            "snow" => "snowy weather",
                            "thunderstorm" => "stormy weather",
                            _ => "weather"
                        };

                        // Fetch weather background image for each forecast item
                        string forecastBackgroundUrl = "https://source.unsplash.com/1920x1080/?weather"; // Default fallback
                        try
                        {
                            var forecastUnsplashResponse = client.GetAsync($"{unsplashBaseUrl}?query={forecastQuery}&per_page=1&w=1920&h=1080&client_id={unsplashAccessKey}").Result;
                            if (forecastUnsplashResponse.IsSuccessStatusCode)
                            {
                                var forecastUnsplashJson = forecastUnsplashResponse.Content.ReadAsStringAsync().Result;
                                var forecastUnsplashDoc = JsonDocument.Parse(forecastUnsplashJson);
                                forecastBackgroundUrl = forecastUnsplashDoc.RootElement.GetProperty("results")[0].GetProperty("urls").GetProperty("regular").GetString()!;
                            }
                            else
                            {
                                _logger.LogWarning("Failed to fetch forecast background for {Condition}: {Reason}", forecastQuery, forecastUnsplashResponse.ReasonPhrase);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Error fetching forecast background for {Condition}", forecastQuery);
                        }

                        return new ForecastItem
                        {
                            DateTime = DateTimeOffset.FromUnixTimeSeconds(item.GetProperty("dt").GetInt64()).DateTime,
                            Temperature = item.GetProperty("main").GetProperty("temp").GetDouble(),
                            Description = item.GetProperty("weather")[0].GetProperty("description").GetString()!,
                            Icon = item.GetProperty("weather")[0].GetProperty("icon").GetString()!,
                            WeatherBackgroundUrl = forecastBackgroundUrl
                        };
                    })
                    .Take(5)
                    .ToList();
            }
            else
            {
                _logger.LogWarning("Failed to fetch forecast for {Location}: {Reason}", location, forecastResponse.ReasonPhrase);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error fetching forecast for {Location}", location);
        }

        // City photo
        try
        {
            _logger.LogInformation("Fetching city photo for {Location}", location);
            var unsplashResponse = await client.GetAsync($"{unsplashBaseUrl}?query={location}&per_page=1&w=1920&h=1080&client_id={unsplashAccessKey}");
            if (unsplashResponse.IsSuccessStatusCode)
            {
                var unsplashJson = await unsplashResponse.Content.ReadAsStringAsync();
                var unsplashDoc = JsonDocument.Parse(unsplashJson);
                weather.CityPhotoUrl = unsplashDoc.RootElement.GetProperty("results")[0].GetProperty("urls").GetProperty("regular").GetString()!;
            }
            else
            {
                _logger.LogWarning("Failed to fetch city photo for {Location}: {Reason}", location, unsplashResponse.ReasonPhrase);
                weather.CityPhotoUrl = "https://source.unsplash.com/1920x1080/?nature";
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error fetching city photo for {Location}", location);
            weather.CityPhotoUrl = "https://source.unsplash.com/1920x1080/?nature";
        }

        // Save search
        try
        {
            _logger.LogInformation("Saving search history for {Location}", location);
            var search = new SearchHistory
            {
                Location = location,
                SearchTime = DateTime.UtcNow
            };
            await _searchHistory.InsertOneAsync(search);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving search history for {Location}", location);
            throw new Exception($"Error saving search history: {ex.Message}");
        }

        return weather;
    }

    public async Task<List<SearchHistory>> GetSearchHistoryAsync()
    {
        LogInitialization(); // Log on first use

        try
        {
            _logger.LogInformation("Fetching search history");
            return await _searchHistory.Find(_ => true).SortByDescending(s => s.SearchTime).Limit(5).ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching search history");
            throw new Exception($"Error fetching search history: {ex.Message}");
        }
    }

    public async Task<string> GetRandomBackgroundImageUrl()
    {
        LogInitialization(); // Log on first use

        var client = _httpClientFactory.CreateClient();
        try
        {
            _logger.LogInformation("Fetching random background image for query: nature");
            var unsplashResponse = await client.GetAsync($"{unsplashBaseUrl}?query=nature&per_page=1&w=1920&h=1080&orientation=landscape&client_id={unsplashAccessKey}");
            if (unsplashResponse.IsSuccessStatusCode)
            {
                var unsplashJson = await unsplashResponse.Content.ReadAsStringAsync();
                var unsplashDoc = JsonDocument.Parse(unsplashJson);
                var imageUrl = unsplashDoc.RootElement.GetProperty("results")[0].GetProperty("urls").GetProperty("regular").GetString()!;
                _logger.LogInformation("Successfully fetched background image URL: {ImageUrl}", imageUrl);
                return imageUrl;
            }
            else
            {
                _logger.LogWarning("Failed to fetch background image: {Reason}", unsplashResponse.ReasonPhrase);
                return "https://via.placeholder.com/1920x1080.png?text=Default+Nature+Image";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching random background image");
            return "https://via.placeholder.com/1920x1080.png?text=Default+Nature+Image";
        }
    }
}