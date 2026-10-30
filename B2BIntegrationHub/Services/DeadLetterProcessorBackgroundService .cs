using B2BIntegrationHub.Models;
using B2BIntegrationHub.Utils;
using MongoDB.Driver;

namespace B2BIntegrationHub.Services;

public class DeadLetterProcessorBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DeadLetterProcessorBackgroundService> _logger;

    public DeadLetterProcessorBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<DeadLetterProcessorBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var mongoCollection = scope.ServiceProvider.GetRequiredService<IMongoCollection<DeadLetterItem>>();

                var filter = Builders<DeadLetterItem>.Filter.Empty;
                var pendingBatches = await mongoCollection.Find(filter).Limit(10).ToListAsync(stoppingToken);

                foreach (var batch in pendingBatches)
                {
                    if (batch.Payload == null || batch.Payload.Count == 0)
                    {
                        await mongoCollection.DeleteOneAsync(x => x.Id == batch.Id, stoppingToken);
                        continue;
                    }

                    try
                    {
                        _logger.LogInformation("Recovering dead-letter batch {Id} with {Count} items at {time}", batch.Id, batch.Payload.Count, Helper.TimeTillSeconds());

                        var requests = batch.Payload.Select(p =>
                            new ReplaceOneModel<ProductItem>(
                                Builders<ProductItem>.Filter.Eq(x => x.Id, p.Id),
                                p
                            )
                            {
                                IsUpsert = true
                            }
                        ).ToList();

                        var productCollection = scope.ServiceProvider.GetRequiredService<IMongoCollection<ProductItem>>();
                        await productCollection.BulkWriteAsync(requests, cancellationToken: stoppingToken);

                        await mongoCollection.DeleteOneAsync(x => x.Id == batch.Id, stoppingToken);
                        _logger.LogInformation("Successfully recovered and removed batch {Id} from DLQ at {time}", batch.Id, Helper.TimeTillSeconds());
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to recover batch {Id} at {time}. Will retry later.", batch.Id, Helper.TimeTillSeconds());
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred in Dead Letter Processor worker at {time}.", Helper.TimeTillSeconds());
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}
