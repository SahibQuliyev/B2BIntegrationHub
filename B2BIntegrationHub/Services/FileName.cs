using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using B2BIntegrationHub.Models;

namespace B2BIntegrationHub.Services;

public class WebhookService
{
    private readonly string _secret;
    private readonly ILogger<WebhookService> _logger;

    public WebhookService(IConfiguration configuration, ILogger<WebhookService> logger)
    {
        _logger = logger;
        _secret = configuration["SecretKey"] ?? throw new InvalidOperationException("SecretKey is not configured");
    }

    public async Task<(bool IsSuccess, string? ErrorMessage, List<ProductItem>? Products)> ProcessBatchWebhookAsync(string rawBody, string? signatureHeader)
    {
        if (string.IsNullOrEmpty(rawBody))
        {
            _logger.LogWarning("Request body is empty");
            return (false, "Request body is empty", null);
        }

        if (string.IsNullOrEmpty(signatureHeader))
        {
            _logger.LogWarning("Missing X-Hub-Signature header");
            return (false, "Missing X-Hub-Signature header", null);
        }

        var incomingHash = signatureHeader.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase)
            ? signatureHeader["sha256=".Length..]
            : signatureHeader;

        var computedHash = ComputeHmacSha256(rawBody, _secret);

        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computedHash),
                Encoding.UTF8.GetBytes(incomingHash)))
        {
            _logger.LogWarning("Invalid HMAC signature");
            return (false, "Invalid HMAC signature", null);
        }

        List<ProductItem>? products;
        try
        {
            products = JsonSerializer.Deserialize<List<ProductItem>>(rawBody, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to deserialize webhook payload");
            return (false, "Invalid JSON format", null);
        }

        if (products == null || products.Count == 0)
        {
            _logger.LogWarning("Product list is empty after deserialization");
            return (false, "Product list is empty", null);
        }

        return await Task.FromResult<(bool, string?, List<ProductItem>?)>((true, null, products));
    }

    private static string ComputeHmacSha256(string payload, string secret)
    {
        var keyBytes = Encoding.UTF8.GetBytes(secret);
        var payloadBytes = Encoding.UTF8.GetBytes(payload);

        var hashBytes = HMACSHA256.HashData(keyBytes, payloadBytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}
