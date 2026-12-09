using System.ComponentModel.DataAnnotations;
using FCStore.Domain.Entities;
using FCStore.Domain.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace FCStore.Web.Areas.Admin.ViewModels;

public sealed class AdminLoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public sealed class AdminDashboardViewModel
{
    public decimal NetIncome { get; set; }
    public decimal TodayIncome { get; set; }
    public decimal PendingIncome { get; set; }
    public decimal ReturnedAmount { get; set; }
    public int ReturnedOrdersCount { get; set; }
    public int CancelledOrdersCount { get; set; }
    public int DeliveredOrdersCount { get; set; }
    public int TotalOrders { get; set; }
    public int PendingManualPayments { get; set; }
    public int LowStockVariantsCount { get; set; }
    public int AbandonedCartsRecovered { get; set; }
    public int OpenInquiriesCount { get; set; }
    public IReadOnlyList<Order> RecentOrders { get; set; } = [];
    public IReadOnlyList<Order> ReturnedOrders { get; set; } = [];
    public IReadOnlyList<ProductVariant> LowStockVariants { get; set; } = [];
}

public sealed class ProductFormViewModel
{
    public int Id { get; set; }

    [Required]
    public int CategoryId { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(220)]
    public string? Slug { get; set; }

    [MaxLength(500)]
    public string? ShortDescription { get; set; }

    public string? Description { get; set; }
    public string? FabricAndCare { get; set; }
    public string? SizeGuideHtml { get; set; }

    [Range(0, 1000000)]
    public decimal BasePrice { get; set; }

    public decimal? CompareAtPrice { get; set; }
    public ProductBadge Badge { get; set; }
    public string? PromoVideoUrl { get; set; }
    public IFormFile? PromoVideoFile { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }

    [ValidateNever]
    public IReadOnlyList<Category> Categories { get; set; } = [];
    [ValidateNever]
    public IReadOnlyList<ProductVariant> Variants { get; set; } = [];
    [ValidateNever]
    public IReadOnlyList<ProductMedia> Media { get; set; } = [];
}

public sealed class BundleFormViewModel
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(220)]
    public string? Slug { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    public string? ImageUrl { get; set; }
    public IFormFile? ImageFile { get; set; }

    [Range(0, 1000000)]
    public decimal BundlePrice { get; set; }

    public decimal? CompareAtPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }

    public List<int> SelectedProductIds { get; set; } = [];
    [ValidateNever]
    public IReadOnlyList<Product> AllProducts { get; set; } = [];
}

public sealed class StoreSettingViewModel
{
    public int Id { get; set; }
    public string StoreName { get; set; } = "FCMartialArt";
    public string BrandTagline { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "EGP";
    public decimal FreeShippingThreshold { get; set; }
    public string AnnouncementBarTemplate { get; set; } = string.Empty;
    public bool IsAnnouncementBarEnabled { get; set; }

    public string HeroHeadline { get; set; } = string.Empty;
    public string HeroSubheadline { get; set; } = string.Empty;
    public string HeroCtaText { get; set; } = string.Empty;
    public string HeroCtaUrl { get; set; } = string.Empty;
    public string? HeroBackgroundImageUrl { get; set; }
    public string? HeroBackgroundVideoUrl { get; set; }
    public IFormFile? HeroImageFile { get; set; }
    public IFormFile? HeroVideoFile { get; set; }

    public string InstaPayHandle { get; set; } = string.Empty;
    public string InstaPayAccountName { get; set; } = string.Empty;
    public string VodafoneCashNumber { get; set; } = string.Empty;
    public string VodafoneCashAccountName { get; set; } = string.Empty;
    public string ManualPaymentInstructions { get; set; } = string.Empty;

    public string WhatsAppSupportNumber { get; set; } = string.Empty;
    public string SupportEmail { get; set; } = string.Empty;
    public string InstagramUrl { get; set; } = string.Empty;
    public string TikTokUrl { get; set; } = string.Empty;

    public string FooterDescription { get; set; } = string.Empty;
    public string FooterCatalogHeading { get; set; } = string.Empty;
    public string FooterCatalogLinks { get; set; } = string.Empty;
    public string FooterClientCareHeading { get; set; } = string.Empty;
    public string FooterClientCareLinks { get; set; } = string.Empty;
    public string FooterConnectHeading { get; set; } = string.Empty;
    public string FooterPaymentBadges { get; set; } = string.Empty;
    public string FooterCopyrightText { get; set; } = string.Empty;

    public bool EnableAbandonedCartRecovery { get; set; }
    public int AbandonedCartDelayMinutes { get; set; }
    public decimal AbandonedCartDiscountPercent { get; set; }
    public int AbandonedCartCouponExpiryHours { get; set; }
}
