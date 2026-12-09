using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FCStore.Application.Interfaces.Persistence;
using FCStore.Application.Interfaces.Services;
using FCStore.Application.Options;
using FCStore.Domain.Entities;
using FCStore.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FCStore.Infrastructure.Services;

public sealed class WhatsAppService(
    HttpClient httpClient,
    IUnitOfWork unitOfWork,
    IStoreSettingsService settingsService,
    IOptions<WhatsAppOptions> options,
    ILogger<WhatsAppService> logger) : IWhatsAppService
{
    private readonly WhatsAppOptions _options = options.Value;

    public async Task<bool> SendOrderConfirmationAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var order = await unitOfWork.Repository<Order>().Query()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
        {
            return false;
        }

        var phone = NormalizeEgyptPhone(order.CustomerPhone);
        var payload = new
        {
            messaging_product = "whatsapp",
            to = phone,
            type = "template",
            template = new
            {
                name = _options.OrderConfirmationTemplate,
                language = new { code = "en" },
                components = new object[]
                {
                    new
                    {
                        type = "body",
                        parameters = new object[]
                        {
                            new { type = "text", text = order.CustomerFullName },
                            new { type = "text", text = order.OrderNumber },
                            new { type = "text", text = $"{order.TotalAmount:N2} EGP" }
                        }
                    }
                }
            }
        };

        var sent = await DispatchAsync(phone, WhatsAppMessageType.OrderConfirmation, _options.OrderConfirmationTemplate, payload, orderId, null, cancellationToken);
        if (sent)
        {
            order.WhatsAppConfirmationSent = true;
            unitOfWork.Repository<Order>().Update(order);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return sent;
    }

    public async Task<bool> SendAbandonedCartRecoveryAsync(
        int cartId,
        string recoveryCouponCode,
        decimal discountPercent,
        CancellationToken cancellationToken = default)
    {
        var cart = await unitOfWork.Repository<Cart>().Query()
            .FirstOrDefaultAsync(c => c.Id == cartId, cancellationToken);

        if (cart is null || string.IsNullOrWhiteSpace(cart.CustomerPhone))
        {
            return false;
        }

        var phone = NormalizeEgyptPhone(cart.CustomerPhone);
        var payload = new
        {
            messaging_product = "whatsapp",
            to = phone,
            type = "template",
            template = new
            {
                name = _options.AbandonedCartTemplate,
                language = new { code = "en" },
                components = new object[]
                {
                    new
                    {
                        type = "body",
                        parameters = new object[]
                        {
                            new { type = "text", text = cart.CustomerName ?? "Streetwear Fam" },
                            new { type = "text", text = $"{discountPercent:0}%" },
                            new { type = "text", text = recoveryCouponCode }
                        }
                    }
                }
            }
        };

        return await DispatchAsync(phone, WhatsAppMessageType.AbandonedCartRecovery, _options.AbandonedCartTemplate, payload, null, cartId, cancellationToken);
    }

    public async Task<bool> SendPaymentStatusUpdateAsync(
        int orderId,
        bool approved,
        string? note = null,
        CancellationToken cancellationToken = default)
    {
        var order = await unitOfWork.Repository<Order>().Query()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
        {
            return false;
        }

        var phone = NormalizeEgyptPhone(order.CustomerPhone);
        var statusLabel = approved ? "Approved & Confirmed" : $"Declined ({note ?? "Please re-check transfer proof"})";
        var payload = new
        {
            messaging_product = "whatsapp",
            to = phone,
            type = "template",
            template = new
            {
                name = _options.PaymentStatusTemplate,
                language = new { code = "en" },
                components = new object[]
                {
                    new
                    {
                        type = "body",
                        parameters = new object[]
                        {
                            new { type = "text", text = order.OrderNumber },
                            new { type = "text", text = statusLabel }
                        }
                    }
                }
            }
        };

        return await DispatchAsync(phone, WhatsAppMessageType.PaymentApproved, _options.PaymentStatusTemplate, payload, orderId, null, cancellationToken);
    }

    public async Task<bool> SendAdminOrderAlertAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var order = await unitOfWork.Repository<Order>().Query()
            .AsNoTracking()
            .Include(o => o.Governorate)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
        {
            return false;
        }

        var settings = await settingsService.GetAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(settings.WhatsAppSupportNumber))
        {
            logger.LogWarning("Admin WhatsApp alert skipped for {OrderNumber}: WhatsAppSupportNumber is not configured.", order.OrderNumber);
            return false;
        }

        var adminPhone = NormalizeEgyptPhone(settings.WhatsAppSupportNumber);
        var itemsText = string.Join(", ", order.Items.Select(i => $"{i.Quantity}x {i.ProductNameSnapshot} ({i.VariantSummarySnapshot})"));
        var message =
            $"New Order: {order.OrderNumber}\n" +
            $"Customer: {order.CustomerFullName} ({order.CustomerPhone})\n" +
            $"Address: {order.Governorate?.NameEn}, {order.CityOrArea}, {order.StreetAddress}\n" +
            $"Payment: {order.PaymentMethod} ({order.PaymentStatus})\n" +
            $"Order Status: {order.Status}\n" +
            $"Items: {itemsText}\n" +
            $"Total: {order.TotalAmount:N2} EGP";

        var payload = new
        {
            messaging_product = "whatsapp",
            to = adminPhone,
            type = "text",
            text = new { preview_url = false, body = message }
        };

        return await DispatchAsync(adminPhone, WhatsAppMessageType.AdminOrderAlert, "admin_order_alert", payload, orderId, null, cancellationToken);
    }

    private async Task<bool> DispatchAsync(
        string phone,
        WhatsAppMessageType messageType,
        string templateName,
        object payload,
        int? orderId,
        int? cartId,
        CancellationToken cancellationToken)
    {
        var payloadJson = JsonSerializer.Serialize(payload);
        var log = new WhatsAppLog
        {
            RecipientPhone = phone,
            MessageType = messageType,
            TemplateName = templateName,
            PayloadJson = payloadJson,
            OrderId = orderId,
            CartId = cartId
        };

        if (!_options.IsEnabled || string.IsNullOrWhiteSpace(_options.PhoneNumberId) || string.IsNullOrWhiteSpace(_options.AccessToken))
        {
            logger.LogInformation("WhatsApp Cloud API disabled/unconfigured; logged {MessageType} for {Phone}", messageType, phone);
            log.Status = WhatsAppMessageStatus.Sent;
            log.ProviderMessageId = $"stub-{Guid.NewGuid():N}";
            await unitOfWork.Repository<WhatsAppLog>().AddAsync(log, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        try
        {
            var endpoint = $"{_options.GraphApiBaseUrl.TrimEnd('/')}/{_options.PhoneNumberId}/messages";
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.AccessToken);
            request.Content = JsonContent.Create(payload);

            using var response = await httpClient.SendAsync(request, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                log.Status = WhatsAppMessageStatus.Sent;
                using var doc = JsonDocument.Parse(responseBody);
                if (doc.RootElement.TryGetProperty("messages", out var msgs) && msgs.GetArrayLength() > 0)
                {
                    log.ProviderMessageId = msgs[0].TryGetProperty("id", out var id) ? id.GetString() : null;
                }
            }
            else
            {
                log.Status = WhatsAppMessageStatus.Failed;
                log.ErrorMessage = $"HTTP {(int)response.StatusCode}: {responseBody}";
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "WhatsApp Cloud API call failed for {Phone}", phone);
            log.Status = WhatsAppMessageStatus.Failed;
            log.ErrorMessage = ex.Message;
        }

        await unitOfWork.Repository<WhatsAppLog>().AddAsync(log, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return log.Status == WhatsAppMessageStatus.Sent;
    }

    private static string NormalizeEgyptPhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("00"))
        {
            digits = digits[2..];
        }
        if (digits.StartsWith("01") && digits.Length == 11)
        {
            return "2" + digits;
        }
        return digits;
    }
}
