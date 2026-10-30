using MongoDB.Driver;
using Polly;
using Polly.Retry;

namespace B2BIntegrationHub.Utils;

public static class MongoResiliencePolicies
{
    public static ResiliencePipeline CreateMongoRetryPipeline(ILogger logger)
    {
        return new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                ShouldHandle = new PredicateBuilder()
                    .Handle<MongoException>()
                    .Handle<TimeoutException>(),
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromSeconds(2),
                BackoffType = DelayBackoffType.Exponential,
                OnRetry = args =>
                {
                    logger.LogWarning(
                        args.Outcome.Exception,
                        "Mongo operation failed. Waiting {Delay} before retry attempt {Attempt}...",
                        args.RetryDelay,
                        args.AttemptNumber + 1
                    );
                    return ValueTask.CompletedTask;
                }
            })
            .Build();
    }
}
