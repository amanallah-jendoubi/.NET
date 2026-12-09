using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace tp_git.Models;

public class MovieReview
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MovieId { get; set; }
    public string ReviewerName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public List<string> Tags { get; set; } = [];
    public bool? Spoiler { get; set; }
    public string? Language { get; set; }
    public DateTime CreatedAt { get; set; }
}
