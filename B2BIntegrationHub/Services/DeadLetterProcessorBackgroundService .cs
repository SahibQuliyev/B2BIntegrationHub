using B2BIntegrationHub.Models;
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
                var mongoConnector = scope.ServiceProvider.GetRequiredService<MongoConnector>();

                var filter = Builders<DeadLetterItem>.Filter.Empty;
                var pendingBatches = await mongoConnector.GetDeadLetterItems(filter, 10, stoppingToken);

                foreach (var batch in pendingBatches)
                {
                    if (batch.Payload == null || batch.Payload.Count == 0)
                    {
                        await mongoConnector.DeleteAsync(batch, stoppingToken);
                        continue;
                    }

                    try
                    {
                        _logger.LogInformation("Recovering dead-letter batch {Id} with {Count} items at {time}", batch.Id, batch.Payload.Count, DateTime.UtcNow);

                        await mongoConnector.SaveAsync(batch.Payload, stoppingToken);

                        await mongoConnector.DeleteAsync(batch, stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to recover batch {Id} at {time}. Will retry later.", batch.Id, DateTime.UtcNow);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred in Dead Letter Processor worker at {time}.", DateTime.UtcNow);
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}
