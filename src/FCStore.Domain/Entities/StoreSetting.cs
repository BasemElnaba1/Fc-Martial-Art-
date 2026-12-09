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

    public string FooterDescription { get; set; } = "Heavyweight Egyptian cotton cuts crafted for the streets of Cairo & Alexandria. Nationwide Bosta courier delivery across all 27 Governorates.";
    public string FooterCatalogHeading { get; set; } = "Catalog";
    public string FooterCatalogLinks { get; set; } = "Shop All Drops|/Shop\nCurated Bundles|/Shop/Bundles\nHeavyweight Hoodies|/Shop?category=hoodies\nOversized Tees|/Shop?category=oversized-tees\nParachute Cargos|/Shop?category=cargos";
    public string FooterClientCareHeading { get; set; } = "Client Care";
    public string FooterClientCareLinks { get; set; } = "About Us|/Pages/About\nContact Us|/Pages/Contact\nFAQ|/Pages/Faq\nShipping & Returns|/Pages/ShippingReturns\nTerms & Conditions|/Pages/Terms\nAccount / Login|/Account/Login\nAdmin Portal|/Admin";
    public string FooterConnectHeading { get; set; } = "Connect & Pay";
    public string FooterPaymentBadges { get; set; } = "COD, InstaPay";
    public string FooterCopyrightText { get; set; } = "EGYPT. ALL RIGHTS RESERVED.";

    public bool EnableAbandonedCartRecovery { get; set; } = true;
    public int AbandonedCartDelayMinutes { get; set; } = 120;
    public decimal AbandonedCartDiscountPercent { get; set; } = 10m;
    public int AbandonedCartCouponExpiryHours { get; set; } = 24;
}
