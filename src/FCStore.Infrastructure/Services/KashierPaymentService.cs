using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FCStore.Application.Interfaces.Services;
using FCStore.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FCStore.Infrastructure.Services;

public sealed class KashierPaymentService(
    HttpClient httpClient,
    IOptions<KashierOptions> options,
    ILogger<KashierPaymentService> logger) : IPaymentGatewayService
{
    private readonly KashierOptions _options = options.Value;
    public string ProviderName => "Kashier";

    public Task<PaymentIntentResult> CreatePaymentIntentAsync(
        PaymentIntentRequest request,
        CancellationToken cancellationToken = default)
    {
        _ = httpClient;

        if (string.IsNullOrWhiteSpace(_options.MerchantId) || string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            logger.LogInformation("Kashier keys not configured; returning sandbox stub redirect for {OrderNumber}", request.OrderNumber);
            var stubUrl = $"{request.ReturnUrl}?orderNumber={Uri.EscapeDataString(request.OrderNumber)}&provider=Kashier&stub=true";
            return Task.FromResult(new PaymentIntentResult(true, ProviderName, stubUrl, $"KS-{request.OrderNumber}", null));
        }

        var amountStr = request.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        var path = $"/?payment={_options.MerchantId}.{request.OrderNumber}.{amountStr}.{request.CurrencyCode}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_options.ApiKey));
        var hash = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(path))).ToLowerInvariant();

        var url = $"{_options.BaseUrl.TrimEnd('/')}/?merchantId={Uri.EscapeDataString(_options.MerchantId)}" +
                  $"&orderId={Uri.EscapeDataString(request.OrderNumber)}" +
                  $"&amount={Uri.EscapeDataString(amountStr)}" +
                  $"&currency={Uri.EscapeDataString(request.CurrencyCode)}" +
                  $"&hash={hash}" +
                  $"&mode={Uri.EscapeDataString(_options.Mode)}" +
                  $"&merchantRedirect={Uri.EscapeDataString(request.ReturnUrl)}" +
                  $"&serverWebhook={Uri.EscapeDataString(request.WebhookUrl)}";

        return Task.FromResult(new PaymentIntentResult(true, ProviderName, url, $"KS-{request.OrderNumber}", null));
    }

    public Task<PaymentWebhookResult> VerifyWebhookAsync(
        string payload,
        IDictionary<string, string> headers,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            var data = doc.RootElement.TryGetProperty("data", out var d) ? d : doc.RootElement;

            var status = data.TryGetProperty("paymentStatus", out var ps) ? ps.GetString() : null;
            var isPaid = string.Equals(status, "SUCCESS", StringComparison.OrdinalIgnoreCase);
            var orderId = data.TryGetProperty("merchantOrderId", out var mo) ? mo.GetString() : null;
            var txnId = data.TryGetProperty("transactionId", out var tx) ? tx.GetString() : null;

            if (string.IsNullOrWhiteSpace(_options.SecretKey))
            {
                return Task.FromResult(new PaymentWebhookResult(true, isPaid, orderId, txnId, orderId, isPaid ? null : status));
            }

            headers.TryGetValue("x-kashier-signature", out var signature);
            if (string.IsNullOrWhiteSpace(signature))
            {
                return Task.FromResult(new PaymentWebhookResult(false, false, orderId, txnId, orderId, "Missing Kashier signature"));
            }

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_options.SecretKey));
            var computed = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
            var isValid = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computed),
                Encoding.UTF8.GetBytes(signature.Trim().ToLowerInvariant()));

            return Task.FromResult(new PaymentWebhookResult(isValid, isValid && isPaid, orderId, txnId, orderId, isValid ? null : "Invalid Kashier signature"));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Kashier webhook verification failed");
            return Task.FromResult(new PaymentWebhookResult(false, false, null, null, null, ex.Message));
        }
    }
}
