using System.Text.Json;
using B2BIntegrationHub.Hubs;
using B2BIntegrationHub.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace B2BIntegrationHub.Controllers;

[ApiController]
[Route("api/webhook")]
public class WebhookController : ControllerBase
{
    private readonly MongoConnector _mongoConnector;
    private readonly WebhookService _webhookService;
    private readonly IHubContext<IntegrationHub> _hubContext;
    private readonly ILogger<WebhookController> _logger;

    public WebhookController(MongoConnector mongoConnector, IHubContext<IntegrationHub> hubContext, ILogger<WebhookController> logger, WebhookService webhookService)
    {
        _mongoConnector = mongoConnector;
        _hubContext = hubContext;
        _logger = logger;
        _webhookService = webhookService;
    }

    [HttpPost("batch")]
    public async Task<IActionResult> UpsertProductsBatch([FromBody] JsonElement payloadElement, CancellationToken cancellationToken)
    {
        var rawBody = payloadElement.GetRawText();
        var signatureHeader = Request.Headers["X-Hub-Signature"].ToString();

        var (isSuccess, errorMessage, products) = await _webhookService.ProcessBatchWebhookAsync(rawBody, signatureHeader);

        if (!isSuccess)
        {
            if (errorMessage!.Contains("signature") || errorMessage.Contains("header"))
            {
                return Unauthorized(new { error = errorMessage });
            }
            return BadRequest(new { error = errorMessage });
        }

        var result = await _mongoConnector.SaveAsync(products!, cancellationToken);

        _logger.LogInformation("Products processed and saved at {time}: {count}", DateTime.UtcNow, products!.Count);

        //await _hubContext.Clients.All.SendAsync("ReceiveProductUpdate", products.Count);

        return Ok(new
        {
            processedCount = products.Count,
            matched = result.Matched,
            inserted = result.Inserted
        });
    }
}
