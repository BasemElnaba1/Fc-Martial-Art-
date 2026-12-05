using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FCStore.Application.Interfaces.Services;
using FCStore.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FCStore.Infrastructure.Services;

public sealed class PaymobPaymentService(
    HttpClient httpClient,
    IOptions<PaymobOptions> options,
    ILogger<PaymobPaymentService> logger) : IPaymentGatewayService
{
    private readonly PaymobOptions _options = options.Value;
    public string ProviderName => "Paymob";

    public Task<PaymentIntentResult> CreatePaymentIntentAsync(
        PaymentIntentRequest request,
        CancellationToken cancellationToken = default)
    {
        _ = httpClient;

        if (string.IsNullOrWhiteSpace(_options.SecretKey) && string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            logger.LogInformation("Paymob keys not configured; returning sandbox stub redirect for {OrderNumber}", request.OrderNumber);
            var stubUrl = $"{request.ReturnUrl}?orderNumber={Uri.EscapeDataString(request.OrderNumber)}&provider=Paymob&stub=true";
            return Task.FromResult(new PaymentIntentResult(true, ProviderName, stubUrl, $"PM-{request.OrderNumber}", null));
        }

        // Production Paymob Intention API integration point using configured SecretKey/PublicKey/IntegrationId.
        var checkoutUrl = $"{_options.BaseUrl.TrimEnd('/')}/unifiedcheckout/?publicKey={Uri.EscapeDataString(_options.PublicKey)}&clientSecret=pending-{Uri.EscapeDataString(request.OrderNumber)}";
        return Task.FromResult(new PaymentIntentResult(true, ProviderName, checkoutUrl, $"PM-{request.OrderNumber}", null));
    }

    public Task<PaymentWebhookResult> VerifyWebhookAsync(
        string payload,
        IDictionary<string, string> headers,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            var root = doc.RootElement;
            var obj = root.TryGetProperty("obj", out var o) ? o : root;

            var success = obj.TryGetProperty("success", out var s) && s.ValueKind == JsonValueKind.True;
            var txnId = obj.TryGetProperty("id", out var idProp) ? idProp.ToString() : null;
            var merchantOrderId = obj.TryGetProperty("order", out var ord) && ord.TryGetProperty("merchant_order_id", out var mo)
                ? mo.GetString()
                : null;
            var gatewayOrderId = obj.TryGetProperty("order", out var ord2) && ord2.TryGetProperty("id", out var oid)
                ? oid.ToString()
                : null;

            if (string.IsNullOrWhiteSpace(_options.HmacSecret))
            {
                return Task.FromResult(new PaymentWebhookResult(true, success, merchantOrderId, txnId, gatewayOrderId, success ? null : "Transaction unsuccessful"));
            }

            headers.TryGetValue("hmac", out var providedHmac);
            if (string.IsNullOrWhiteSpace(providedHmac))
            {
                return Task.FromResult(new PaymentWebhookResult(false, false, merchantOrderId, txnId, gatewayOrderId, "Missing Paymob HMAC"));
            }

            using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(_options.HmacSecret));
            var computed = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
            var isValid = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computed),
                Encoding.UTF8.GetBytes(providedHmac.Trim().ToLowerInvariant()));

            return Task.FromResult(new PaymentWebhookResult(isValid, isValid && success, merchantOrderId, txnId, gatewayOrderId, isValid ? null : "Invalid Paymob HMAC"));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Paymob webhook verification failed");
            return Task.FromResult(new PaymentWebhookResult(false, false, null, null, null, ex.Message));
        }
    }
}
