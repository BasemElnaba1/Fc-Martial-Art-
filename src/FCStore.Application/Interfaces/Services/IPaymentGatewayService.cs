using FCStore.Domain.Enums;

namespace FCStore.Application.Interfaces.Services;

public interface IPaymentGatewayService
{
    string ProviderName { get; }
    Task<PaymentIntentResult> CreatePaymentIntentAsync(PaymentIntentRequest request, CancellationToken cancellationToken = default);
    Task<PaymentWebhookResult> VerifyWebhookAsync(string payload, IDictionary<string, string> headers, CancellationToken cancellationToken = default);
}

public interface IPaymentGatewayFactory
{
    IPaymentGatewayService GetProvider(PaymentMethod method);
    IPaymentGatewayService GetProvider(string providerName);
}

public sealed record PaymentIntentRequest(
    string OrderNumber,
    decimal Amount,
    string CurrencyCode,
    string CustomerName,
    string CustomerPhone,
    string? CustomerEmail,
    string ReturnUrl,
    string WebhookUrl);

public sealed record PaymentIntentResult(
    bool Succeeded,
    string ProviderName,
    string? RedirectUrl,
    string? GatewayOrderId,
    string? ErrorMessage);

public sealed record PaymentWebhookResult(
    bool IsValidSignature,
    bool IsPaid,
    string? OrderNumber,
    string? GatewayTransactionId,
    string? GatewayOrderId,
    string? FailureReason);
