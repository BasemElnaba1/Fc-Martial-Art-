using FCStore.Domain.Common;

namespace FCStore.Domain.Entities;

public class StoreSetting : BaseEntity
{
    public string StoreName { get; set; } = "FCMartialArt";
    public string BrandTagline { get; set; } = "CAIRO STREETWEAR CULTURE";
    public string CurrencyCode { get; set; } = "EGP";

    public decimal FreeShippingThreshold { get; set; } = 2500m;
    public string AnnouncementBarTemplate { get; set; } = "FREE SHIPPING ON ORDERS OVER {threshold} EGP";
    public bool IsAnnouncementBarEnabled { get; set; } = true;

    public string HeroHeadline { get; set; } = "BUILT IN THE DARK";
    public string HeroSubheadline { get; set; } = "HEAVYWEIGHT EGYPTIAN COTTON. LIMITED SEASONAL DROPS.";
    public string HeroCtaText { get; set; } = "SHOP DROP 01";
    public string HeroCtaUrl { get; set; } = "/Shop";
    public string? HeroBackgroundImageUrl { get; set; }
    public string? HeroBackgroundVideoUrl { get; set; }

    public string InstaPayHandle { get; set; } = string.Empty;
    public string InstaPayAccountName { get; set; } = string.Empty;
    public string VodafoneCashNumber { get; set; } = string.Empty;
    public string VodafoneCashAccountName { get; set; } = string.Empty;
    public string ManualPaymentInstructions { get; set; } = string.Empty;

    public string WhatsAppSupportNumber { get; set; } = string.Empty;
    public string SupportEmail { get; set; } = string.Empty;
    public string InstagramUrl { get; set; } = string.Empty;
    public string TikTokUrl { get; set; } = string.Empty;

    public bool EnableAbandonedCartRecovery { get; set; } = true;
    public int AbandonedCartDelayMinutes { get; set; } = 120;
    public decimal AbandonedCartDiscountPercent { get; set; } = 10m;
    public int AbandonedCartCouponExpiryHours { get; set; } = 24;
}
