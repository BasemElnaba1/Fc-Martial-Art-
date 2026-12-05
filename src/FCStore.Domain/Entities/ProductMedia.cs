using FCStore.Domain.Common;

namespace FCStore.Domain.Entities;

public class ProductMedia : BaseEntity
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public string Url { get; set; } = string.Empty;
    public string? AltText { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsHoverImage { get; set; }
    public bool IsVideo { get; set; }
    public int DisplayOrder { get; set; }
}
