using MongoDB.Bson.Serialization.Attributes;

namespace WeatherAppApi.Models;

public class WeatherResponse
{
    public string City { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public double Temperature { get; set; }
    public string Description { get; set; } = string.Empty;
    public double Humidity { get; set; }
    public double WindSpeed { get; set; }
    public string Icon { get; set; } = string.Empty;
    public string CityPhotoUrl { get; set; } = string.Empty;
    public string WeatherBackgroundUrl { get; set; } = string.Empty; // Weather background image
    public List<ForecastItem> Forecast { get; set; } = [];
}

public class ForecastItem
{
    public DateTime DateTime { get; set; }
    public double Temperature { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string WeatherBackgroundUrl { get; set; } = string.Empty; // Forecast background image
}