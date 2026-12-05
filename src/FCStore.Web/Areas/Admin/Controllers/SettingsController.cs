using FCStore.Application.Interfaces.Services;
using FCStore.Web.Areas.Admin.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FCStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class SettingsController(
    IStoreSettingsService settingsService,
    IFileStorageService fileStorageService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var s = await settingsService.GetAsync(cancellationToken);
        return View(new StoreSettingViewModel
        {
            Id = s.Id,
            StoreName = s.StoreName,
            BrandTagline = s.BrandTagline,
            CurrencyCode = s.CurrencyCode,
            FreeShippingThreshold = s.FreeShippingThreshold,
            AnnouncementBarTemplate = s.AnnouncementBarTemplate,
            IsAnnouncementBarEnabled = s.IsAnnouncementBarEnabled,
            HeroHeadline = s.HeroHeadline,
            HeroSubheadline = s.HeroSubheadline,
            HeroCtaText = s.HeroCtaText,
            HeroCtaUrl = s.HeroCtaUrl,
            HeroBackgroundImageUrl = s.HeroBackgroundImageUrl,
            HeroBackgroundVideoUrl = s.HeroBackgroundVideoUrl,
            InstaPayHandle = s.InstaPayHandle,
            InstaPayAccountName = s.InstaPayAccountName,
            VodafoneCashNumber = s.VodafoneCashNumber,
            VodafoneCashAccountName = s.VodafoneCashAccountName,
            ManualPaymentInstructions = s.ManualPaymentInstructions,
            WhatsAppSupportNumber = s.WhatsAppSupportNumber,
            SupportEmail = s.SupportEmail,
            InstagramUrl = s.InstagramUrl,
            TikTokUrl = s.TikTokUrl,
            EnableAbandonedCartRecovery = s.EnableAbandonedCartRecovery,
            AbandonedCartDelayMinutes = s.AbandonedCartDelayMinutes,
            AbandonedCartDiscountPercent = s.AbandonedCartDiscountPercent,
            AbandonedCartCouponExpiryHours = s.AbandonedCartCouponExpiryHours
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(StoreSettingViewModel model, CancellationToken cancellationToken)
    {
        var setting = await settingsService.GetAsync(cancellationToken);

        var heroImage = model.HeroBackgroundImageUrl;
        if (model.HeroImageFile is { Length: > 0 })
        {
            await using var stream = model.HeroImageFile.OpenReadStream();
            heroImage = await fileStorageService.SaveFileAsync(stream, model.HeroImageFile.FileName, "hero", cancellationToken);
        }

        var heroVideo = model.HeroBackgroundVideoUrl;
        if (model.HeroVideoFile is { Length: > 0 })
        {
            await using var stream = model.HeroVideoFile.OpenReadStream();
            heroVideo = await fileStorageService.SaveFileAsync(stream, model.HeroVideoFile.FileName, "videos", cancellationToken);
        }

        setting.StoreName = model.StoreName.Trim();
        setting.BrandTagline = model.BrandTagline.Trim();
        setting.CurrencyCode = model.CurrencyCode.Trim();
        setting.FreeShippingThreshold = model.FreeShippingThreshold;
        setting.AnnouncementBarTemplate = model.AnnouncementBarTemplate.Trim();
        setting.IsAnnouncementBarEnabled = model.IsAnnouncementBarEnabled;
        setting.HeroHeadline = model.HeroHeadline.Trim();
        setting.HeroSubheadline = model.HeroSubheadline.Trim();
        setting.HeroCtaText = model.HeroCtaText.Trim();
        setting.HeroCtaUrl = model.HeroCtaUrl.Trim();
        setting.HeroBackgroundImageUrl = heroImage;
        setting.HeroBackgroundVideoUrl = heroVideo;
        setting.InstaPayHandle = model.InstaPayHandle.Trim();
        setting.InstaPayAccountName = model.InstaPayAccountName.Trim();
        setting.VodafoneCashNumber = model.VodafoneCashNumber.Trim();
        setting.VodafoneCashAccountName = model.VodafoneCashAccountName.Trim();
        setting.ManualPaymentInstructions = model.ManualPaymentInstructions.Trim();
        setting.WhatsAppSupportNumber = model.WhatsAppSupportNumber.Trim();
        setting.SupportEmail = model.SupportEmail.Trim();
        setting.InstagramUrl = model.InstagramUrl.Trim();
        setting.TikTokUrl = model.TikTokUrl.Trim();
        setting.EnableAbandonedCartRecovery = model.EnableAbandonedCartRecovery;
        setting.AbandonedCartDelayMinutes = model.AbandonedCartDelayMinutes;
        setting.AbandonedCartDiscountPercent = model.AbandonedCartDiscountPercent;
        setting.AbandonedCartCouponExpiryHours = model.AbandonedCartCouponExpiryHours;

        await settingsService.UpdateAsync(setting, cancellationToken);
        TempData["AdminSuccess"] = "Store settings saved.";
        return RedirectToAction(nameof(Index));
    }
}
