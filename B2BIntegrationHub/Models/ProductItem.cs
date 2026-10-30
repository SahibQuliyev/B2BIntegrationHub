using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace B2BIntegrationHub.Models;

public class ProductItem
{
    public const string CollectionName = "Products";

    [BsonElement("id")]
    public required string Id { get; init; }

    [BsonElement("supplierId")]
    public required string SupplierId { get; set; }

    [BsonElement("name")]
    public required string Name { get; set; }

    [BsonElement("price")]
    public decimal Price { get; set; }

    [BsonElement("stock")]
    public int Stock { get; set; }

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
