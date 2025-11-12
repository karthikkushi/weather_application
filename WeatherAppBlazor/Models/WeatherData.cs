using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace WeatherAppBlazor.Models;

// Model for transformed weather data to display
public class WeatherResponse
{
    public string City { get; set; }
    public string Country { get; set; }
    public double Temperature { get; set; }
    public string Description { get; set; }
    public double Humidity { get; set; }
    public double WindSpeed { get; set; }
    public string Icon { get; set; }
    public string CityPhotoUrl { get; set; }
    public string WeatherBackgroundUrl { get; set; }
    public List<ForecastItem> Forecast { get; set; }
}

public class ForecastItem
{
    public DateTime DateTime { get; set; }
    public double Temperature { get; set; }
    public string Description { get; set; }
    public string Icon { get; set; }
    public string WeatherBackgroundUrl { get; set; }
}

// Model for Supabase search_history table
[Table("search_history")]
public class SearchHistory : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; }

    [Column("user_id")]
    public string UserId { get; set; }

    [Column("city")]
    public string City { get; set; }

    [Column("searched_at")]
    public DateTime SearchedAt { get; set; }
}

// Model for Supabase profiles table
[Table("profiles")]
public class Profile : BaseModel
{
    [PrimaryKey("id", false)]
    public string Id { get; set; }

    [Column("username")]
    public string Username { get; set; }

    [Column("email")]
    public string Email { get; set; }
}

// Temporary models for OpenWeatherMap API deserialization
public class WeatherData
{
    public string name { get; set; }
    public Main main { get; set; }
    public List<Weather> weather { get; set; }
    public Wind wind { get; set; }
    public Sys sys { get; set; }
}

public class Main
{
    public double temp { get; set; }
    public double feels_like { get; set; }
    public int humidity { get; set; }
}

public class Weather
{
    public string description { get; set; }
    public string icon { get; set; }
}

public class Wind
{
    public double speed { get; set; }
}

public class Sys
{
    public string country { get; set; }
}

public class ForecastData
{
    public List<ForecastDataItem> list { get; set; }
}

public class ForecastDataItem
{
    public string dt_txt { get; set; }
    public Main main { get; set; }
    public List<Weather> weather { get; set; }
}

// Models for Unsplash API deserialization
public class UnsplashResponse
{
    public List<UnsplashPhoto> Results { get; set; }
}

public class UnsplashPhoto
{
    public UnsplashUrls Urls { get; set; }
}

public class UnsplashUrls
{
    public string Regular { get; set; }
}