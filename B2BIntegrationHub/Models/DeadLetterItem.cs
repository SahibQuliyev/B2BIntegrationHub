using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace B2BIntegrationHub.Models;

public class DeadLetterItem
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public required string Id { get; set; }

    [BsonElement("failedAt")]
    [BsonRepresentation(BsonType.String)]
    public DateTime FailedAt { get; set; }

    [BsonElement("errorMessage")]
    public required string ErrorMessage { get; set; }

    [BsonElement("payload")]
    public List<ProductItem> Payload { get; set; } = [];
}
