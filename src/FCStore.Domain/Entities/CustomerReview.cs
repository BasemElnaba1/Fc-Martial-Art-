using FCStore.Domain.Common;

namespace FCStore.Domain.Entities;

public class CustomerReview : BaseEntity
{
    public int? ProductId { get; set; }
    public Product? Product { get; set; }

    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerCity { get; set; }
    public int Rating { get; set; } = 5;
    public string? Title { get; set; }
    public string Comment { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public bool IsVerifiedPurchase { get; set; }
    public bool IsApproved { get; set; }
    public bool IsFeaturedOnHome { get; set; }
}
