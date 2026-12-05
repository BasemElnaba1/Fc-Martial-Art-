using FCStore.Domain.Common;

namespace FCStore.Domain.Entities;

public class BundleItem : BaseEntity
{
    public int ProductBundleId { get; set; }
    public ProductBundle ProductBundle { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int Quantity { get; set; } = 1;
}
