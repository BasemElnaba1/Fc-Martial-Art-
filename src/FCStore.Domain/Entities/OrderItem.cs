using FCStore.Domain.Common;

namespace FCStore.Domain.Entities;

public class OrderItem : BaseEntity
{
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int? ProductId { get; set; }
    public Product? Product { get; set; }

    public int? ProductVariantId { get; set; }
    public ProductVariant? ProductVariant { get; set; }

    public int? ProductBundleId { get; set; }
    public ProductBundle? ProductBundle { get; set; }

    public string ProductNameSnapshot { get; set; } = string.Empty;
    public string? VariantSummarySnapshot { get; set; }
    public string? SkuSnapshot { get; set; }
    public string? ImageUrlSnapshot { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
}
