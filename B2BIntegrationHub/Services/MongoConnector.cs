using B2BIntegrationHub.Models;
using B2BIntegrationHub.Utils;
using MongoDB.Driver;
using Polly;

namespace B2BIntegrationHub.Services;

public class MongoConnector
{
    private readonly IMongoDatabase _database;
    private readonly ILogger<MongoConnector> _logger;
    private readonly ResiliencePipeline _resiliancePipeline;

    public MongoConnector(IMongoDatabase database, ILogger<MongoConnector> logger)
    {
        _database = database;
        _logger = logger;
        _resiliancePipeline = MongoResiliencePolicies.CreateMongoRetryPipeline(_logger);
    }

    public async Task<IEnumerable<DeadLetterItem>> GetDeadLetterItems(FilterDefinition<DeadLetterItem> filter, int limit = 10, CancellationToken cancellationToken = default)
    {
        var collection = _database.GetCollection<DeadLetterItem>(DeadLetterItem.CollectionName);

        return await collection.Find(filter).Limit(limit).ToListAsync(cancellationToken);
    }

    public async Task<MongoSaveDto> SaveAsync(IEnumerable<ProductItem> products, CancellationToken cancellationToken)
    {
        var requests = products.Select(p =>
            new ReplaceOneModel<ProductItem>(
                Builders<ProductItem>.Filter.Eq(x => x.Id, p.Id),
                p
            )
            {
                IsUpsert = true
            }
        ).ToList();

        var productCollection = _database.GetCollection<ProductItem>(ProductItem.CollectionName);

        var result = await _resiliancePipeline.ExecuteAsync(async ct =>
            await productCollection.BulkWriteAsync(requests, cancellationToken: ct), cancellationToken);

        _logger.LogInformation("Successfully saved {Count} products to MongoDB at {time}", products.Count(), DateTime.UtcNow);
        return new MongoSaveDto(products.Count(), result.MatchedCount);
    }

    public async Task DeleteAsync(DeadLetterItem entity, CancellationToken cancellationToken)
    {
        var collection = _database.GetCollection<DeadLetterItem>(DeadLetterItem.CollectionName);

        var result = await _resiliancePipeline.ExecuteAsync(async ct =>
            await collection.DeleteOneAsync(Builders<DeadLetterItem>.Filter.Eq(x => x.Id, entity.Id), cancellationToken: ct), cancellationToken);

        _logger.LogInformation("Successfully deleted entity with Id {Id} from MongoDB at {time}", entity.Id, DateTime.UtcNow);
    }
}
