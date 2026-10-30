using B2BIntegrationHub.Hubs;
using B2BIntegrationHub.Models;
using B2BIntegrationHub.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using MongoDB.Driver;

namespace B2BIntegrationHub.Controllers;

[ApiController]
[Route("api/webhook")]
public class WebhookController : ControllerBase
{
    private readonly IMongoCollection<ProductItem> _productsCollection;
    private readonly IHubContext<IntegrationHub> _hubContext;
    private readonly ILogger<WebhookController> _logger;
    public WebhookController(IMongoCollection<ProductItem> productsCollection, IHubContext<IntegrationHub> hubContext, ILogger<WebhookController> logger)
    {
        _productsCollection = productsCollection;
        _hubContext = hubContext;
        _logger = logger;
    }

    [HttpPost("batch")]
    public async Task<IActionResult> UpsertProductsBatch([FromBody] List<ProductItem> products)
    {
        if (products == null || products.Count == 0)
        {
            return BadRequest(new { message = "Empty batch received" });
        }

        List<WriteModel<ProductItem>> writeModels = [.. products.Select(p =>
                (WriteModel<ProductItem>)new ReplaceOneModel<ProductItem>(
                    Builders<ProductItem>.Filter.Eq(x => x.Id, p.Id),
                    p
                )
                {
                    IsUpsert = true
                }
            )];

        var result = await _productsCollection.BulkWriteAsync(writeModels);

        _logger.LogInformation("Products processed and saved at {time}: {count}", Helper.TimeTillSeconds(), products.Count);

        //await _hubContext.Clients.All.SendAsync("ReceiveProductUpdate", products.Count);

        return Ok(new
        {
            processedCount = products.Count,
            matched = result.MatchedCount,
            inserted = products.Count - result.MatchedCount
        });
    }
}
