using FCStore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FCStore.Infrastructure.Persistence.Configurations;

public sealed class GovernorateConfiguration : IEntityTypeConfiguration<Governorate>
{
    public void Configure(EntityTypeBuilder<Governorate> builder)
    {
        builder.Property(x => x.NameEn).HasMaxLength(100).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(100).IsRequired();
        builder.Property(x => x.BostaCityCode).HasMaxLength(60);
        builder.Property(x => x.ShippingFee).HasPrecision(18, 2);
        builder.Property(x => x.EstimatedDeliveryTime).HasMaxLength(80).IsRequired();

        builder.HasIndex(x => x.NameEn).IsUnique();
    }
}
