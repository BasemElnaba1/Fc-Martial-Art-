using FCStore.Domain.Common;
using FCStore.Domain.Enums;

namespace FCStore.Domain.Entities;

public class WhatsAppLog : BaseEntity
{
    public string RecipientPhone { get; set; } = string.Empty;
    public WhatsAppMessageType MessageType { get; set; }
    public WhatsAppMessageStatus Status { get; set; } = WhatsAppMessageStatus.Pending;
    public string? TemplateName { get; set; }
    public string? PayloadJson { get; set; }
    public string? ProviderMessageId { get; set; }
    public string? ErrorMessage { get; set; }
    public int? OrderId { get; set; }
    public int? CartId { get; set; }
}
