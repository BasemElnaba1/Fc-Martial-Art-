using FCStore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FCStore.Infrastructure.Persistence.Configurations;

public sealed class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.Property(x => x.Code).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(300);
        builder.Property(x => x.AssignedPhoneNumber).HasMaxLength(32);
        builder.Property(x => x.DiscountValue).HasPrecision(18, 2);
        builder.Property(x => x.MinimumOrderAmount).HasPrecision(18, 2);
        builder.Property(x => x.MaximumDiscountAmount).HasPrecision(18, 2);

        builder.HasIndex(x => x.Code).IsUnique();
    }
}
