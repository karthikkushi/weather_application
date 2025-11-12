using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using WeatherAppApi.Models;
using WeatherAppApi.Services;

namespace WeatherAppApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WeatherController : ControllerBase
{
    private readonly IWeatherService _weatherService;
    private readonly IMongoCollection<SearchHistory> _searchHistoryCollection;

    public WeatherController(IWeatherService weatherService, IMongoDatabase database)
    {
        _weatherService = weatherService;
        _searchHistoryCollection = database.GetCollection<SearchHistory>("SearchHistory");
    }

    [HttpGet("current")]
    public async Task<ActionResult<WeatherResponse>> GetCurrentWeather(string location)
    {
        try
        {
            var weather = await _weatherService.GetWeatherAsync(location);
            return Ok(weather);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("history")]
    public async Task<ActionResult<List<SearchHistory>>> GetSearchHistory()
    {
        try
        {
            var history = await _weatherService.GetSearchHistoryAsync();
            return Ok(history);
        }
        catch (Exception ex)
        {
            return BadRequest($"Failed to retrieve search history: {ex.Message}");
        }
    }

    [HttpGet("background")]
    public async Task<ActionResult<string>> GetBackgroundImageUrl()
    {
        try
        {
            var backgroundUrl = await _weatherService.GetRandomBackgroundImageUrl();
            return Ok(backgroundUrl);
        }
        catch (Exception ex)
        {
            return BadRequest($"Failed to fetch background image URL: {ex.Message}");
        }
    }
}