using FCStore.Domain.Common;

namespace FCStore.Domain.Entities;

public class Cart : BaseEntity
{
    public string SessionId { get; set; } = string.Empty;
    public string? UserId { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerEmail { get; set; }

    public int? CouponId { get; set; }
    public Coupon? Coupon { get; set; }

    public DateTime LastActivityAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsConvertedToOrder { get; set; }
    public bool AbandonedRecoverySent { get; set; }
    public DateTime? AbandonedRecoverySentAtUtc { get; set; }
    public string? RecoveryCouponCode { get; set; }

    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}
