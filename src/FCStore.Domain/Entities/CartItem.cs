using FCStore.Domain.Common;

namespace FCStore.Domain.Entities;

public class CartItem : BaseEntity
{
    public int CartId { get; set; }
    public Cart Cart { get; set; } = null!;

    public int? ProductVariantId { get; set; }
    public ProductVariant? ProductVariant { get; set; }

    public int? ProductBundleId { get; set; }
    public ProductBundle? ProductBundle { get; set; }

    public string? BundleSelectedVariantsJson { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
}
