using FCStore.Domain.Common;
using FCStore.Domain.Enums;

namespace FCStore.Domain.Entities;

public class Order : BaseEntity
{
    public string OrderNumber { get; set; } = string.Empty;
    public string? UserId { get; set; }

    public string CustomerFullName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string? CustomerSecondaryPhone { get; set; }
    public string? CustomerEmail { get; set; }

    public int GovernorateId { get; set; }
    public Governorate Governorate { get; set; } = null!;
    public string CityOrArea { get; set; } = string.Empty;
    public string StreetAddress { get; set; } = string.Empty;
    public string? BuildingFloorApartment { get; set; }
    public string? DeliveryNotes { get; set; }

    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal ShippingFee { get; set; }
    public bool IsFreeShippingApplied { get; set; }
    public decimal TotalAmount { get; set; }

    public int? CouponId { get; set; }
    public Coupon? Coupon { get; set; }
    public string? CouponCodeSnapshot { get; set; }

    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;
    public string? TransferProofImageUrl { get; set; }
    public string? TransferReferenceNote { get; set; }
    public string? PaymentReviewedByAdminId { get; set; }
    public DateTime? PaymentReviewedAtUtc { get; set; }
    public string? PaymentRejectionReason { get; set; }
    public string? PaymentGatewayName { get; set; }
    public string? PaymentGatewayTransactionId { get; set; }
    public string? PaymentGatewayOrderId { get; set; }
    public string? PaymentGatewayRawPayload { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public ShippingProviderType ShippingProvider { get; set; } = ShippingProviderType.Manual;
    public string? TrackingNumber { get; set; }
    public string? ExternalShipmentId { get; set; }
    public string? TrackingStatus { get; set; }
    public DateTime? ShippedAtUtc { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }

    public bool WhatsAppConfirmationSent { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
