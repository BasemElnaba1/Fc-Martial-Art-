using FCStore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FCStore.Infrastructure.Persistence.Configurations;

public sealed class StoreSettingConfiguration : IEntityTypeConfiguration<StoreSetting>
{
    public void Configure(EntityTypeBuilder<StoreSetting> builder)
    {
        builder.Property(x => x.StoreName).HasMaxLength(80).IsRequired();
        builder.Property(x => x.BrandTagline).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(10).IsRequired();
        builder.Property(x => x.FreeShippingThreshold).HasPrecision(18, 2);
        builder.Property(x => x.AbandonedCartDiscountPercent).HasPrecision(18, 2);
        builder.Property(x => x.AnnouncementBarTemplate).HasMaxLength(300).IsRequired();

        builder.Property(x => x.HeroHeadline).HasMaxLength(200).IsRequired();
        builder.Property(x => x.HeroSubheadline).HasMaxLength(400).IsRequired();
        builder.Property(x => x.HeroCtaText).HasMaxLength(80).IsRequired();
        builder.Property(x => x.HeroCtaUrl).HasMaxLength(300).IsRequired();
        builder.Property(x => x.HeroBackgroundImageUrl).HasMaxLength(500);
        builder.Property(x => x.HeroBackgroundVideoUrl).HasMaxLength(500);

        builder.Property(x => x.InstaPayHandle).HasMaxLength(120);
        builder.Property(x => x.InstaPayAccountName).HasMaxLength(160);
        builder.Property(x => x.VodafoneCashNumber).HasMaxLength(40);
        builder.Property(x => x.VodafoneCashAccountName).HasMaxLength(160);
        builder.Property(x => x.ManualPaymentInstructions).HasMaxLength(1500);

        builder.Property(x => x.WhatsAppSupportNumber).HasMaxLength(40);
        builder.Property(x => x.SupportEmail).HasMaxLength(200);
        builder.Property(x => x.InstagramUrl).HasMaxLength(300);
        builder.Property(x => x.TikTokUrl).HasMaxLength(300);
        builder.Property(x => x.FooterDescription).HasMaxLength(600);
        builder.Property(x => x.FooterCatalogHeading).HasMaxLength(80);
        builder.Property(x => x.FooterCatalogLinks).HasMaxLength(2000);
        builder.Property(x => x.FooterClientCareHeading).HasMaxLength(80);
        builder.Property(x => x.FooterClientCareLinks).HasMaxLength(2000);
        builder.Property(x => x.FooterConnectHeading).HasMaxLength(80);
        builder.Property(x => x.FooterPaymentBadges).HasMaxLength(300);
        builder.Property(x => x.FooterCopyrightText).HasMaxLength(200);
    }
}
