using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace WeatherAppApi.Models;

public class SearchHistory
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public DateTime SearchTime { get; set; }
}