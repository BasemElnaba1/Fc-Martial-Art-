using FCStore.Domain.Common;
using FCStore.Domain.Enums;

namespace FCStore.Domain.Entities;

public class Product : BaseEntity
{
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? ShortDescription { get; set; }
    public string? Description { get; set; }
    public string? FabricAndCare { get; set; }
    public string? SizeGuideHtml { get; set; }

    public decimal BasePrice { get; set; }
    public decimal? CompareAtPrice { get; set; }

    public ProductBadge Badge { get; set; } = ProductBadge.None;
    public string? PromoVideoUrl { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }

    public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
    public ICollection<ProductMedia> Media { get; set; } = new List<ProductMedia>();
    public ICollection<CustomerReview> Reviews { get; set; } = new List<CustomerReview>();
    public ICollection<BundleItem> BundleItems { get; set; } = new List<BundleItem>();
}
