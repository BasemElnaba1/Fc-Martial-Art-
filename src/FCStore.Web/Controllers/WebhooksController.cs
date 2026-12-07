using FCStore.Application.Interfaces.Persistence;
using FCStore.Application.Interfaces.Services;
using FCStore.Domain.Entities;
using FCStore.Domain.Enums;
using Hangfire;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Controllers;

[ApiController]
[IgnoreAntiforgeryToken]
[Route("api/webhooks")]
public sealed class WebhooksController(
    IPaymentGatewayFactory paymentGatewayFactory,
    IUnitOfWork unitOfWork,
    IBackgroundJobClient backgroundJobClient,
    ILogger<WebhooksController> logger) : ControllerBase
{
    [HttpPost("paymob")]
    public Task<IActionResult> Paymob(CancellationToken cancellationToken)
        => HandleWebhookAsync("Paymob", cancellationToken);

    [HttpPost("kashier")]
    public Task<IActionResult> Kashier(CancellationToken cancellationToken)
        => HandleWebhookAsync("Kashier", cancellationToken);

    private async Task<IActionResult> HandleWebhookAsync(string providerName, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(cancellationToken);

        var headers = Request.Headers.ToDictionary(
            h => h.Key.ToLowerInvariant(),
            h => h.Value.ToString(),
            StringComparer.OrdinalIgnoreCase);

        if (Request.Query.TryGetValue("hmac", out var queryHmac) && !headers.ContainsKey("hmac"))
        {
            headers["hmac"] = queryHmac.ToString();
        }

        var gateway = paymentGatewayFactory.GetProvider(providerName);
        var verification = await gateway.VerifyWebhookAsync(payload, headers, cancellationToken);

        if (!verification.IsValidSignature)
        {
            logger.LogWarning("Invalid {Provider} webhook signature: {Reason}", providerName, verification.FailureReason);
            return Unauthorized(new { error = verification.FailureReason ?? "Invalid signature" });
        }

        if (string.IsNullOrWhiteSpace(verification.OrderNumber))
        {
            return BadRequest(new { error = "Missing merchant order number" });
        }

        var order = await unitOfWork.Repository<Order>().Query()
            .FirstOrDefaultAsync(o => o.OrderNumber == verification.OrderNumber, cancellationToken);

        if (order is null)
        {
            return NotFound(new { error = "Order not found" });
        }

        order.PaymentGatewayName = providerName;
        order.PaymentGatewayTransactionId = verification.GatewayTransactionId ?? order.PaymentGatewayTransactionId;
        order.PaymentGatewayOrderId = verification.GatewayOrderId ?? order.PaymentGatewayOrderId;
        order.PaymentGatewayRawPayload = payload;

        if (verification.IsPaid)
        {
            order.PaymentStatus = PaymentStatus.Paid;
            if (order.Status == OrderStatus.Pending)
            {
                order.Status = OrderStatus.Confirmed;
            }
        }
        else
        {
            order.PaymentStatus = PaymentStatus.Failed;
            order.PaymentRejectionReason = verification.FailureReason;
        }

        unitOfWork.Repository<Order>().Update(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (verification.IsPaid)
        {
            backgroundJobClient.Enqueue<IWhatsAppService>(w => w.SendOrderConfirmationAsync(order.Id, CancellationToken.None));
            backgroundJobClient.Enqueue<IOrderAutomationService>(a => a.TryAutoCreateShipmentAsync(order.Id, CancellationToken.None));
        }

        return Ok(new { received = true, orderNumber = order.OrderNumber, status = order.PaymentStatus.ToString() });
    }
}
