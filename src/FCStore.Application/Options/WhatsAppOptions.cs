namespace FCStore.Application.Options;

public sealed class WhatsAppOptions
{
    public const string SectionName = "WhatsApp";
    public string GraphApiBaseUrl { get; set; } = "https://graph.facebook.com/v21.0";
    public string PhoneNumberId { get; set; } = string.Empty;
    public string AccessToken { get; set; } = string.Empty;
    public string OrderConfirmationTemplate { get; set; } = "fc_order_confirmation";
    public string AbandonedCartTemplate { get; set; } = "fc_abandoned_cart_recovery";
    public string PaymentStatusTemplate { get; set; } = "fc_payment_status_update";
    public bool IsEnabled { get; set; }
}
