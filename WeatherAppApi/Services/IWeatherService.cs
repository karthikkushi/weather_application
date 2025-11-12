using WeatherAppApi.Models;

namespace WeatherAppApi.Services;

public interface IWeatherService
{
    Task<WeatherResponse> GetWeatherAsync(string location);
    Task<List<SearchHistory>> GetSearchHistoryAsync();
    Task<string> GetRandomBackgroundImageUrl();
}