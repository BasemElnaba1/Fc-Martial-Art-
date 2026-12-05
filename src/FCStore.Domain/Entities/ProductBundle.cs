using FCStore.Domain.Common;

namespace FCStore.Domain.Entities;

public class ProductBundle : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public decimal BundlePrice { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }

    public ICollection<BundleItem> Items { get; set; } = new List<BundleItem>();
}
