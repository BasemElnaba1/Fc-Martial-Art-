using FCStore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FCStore.Infrastructure.Persistence.Configurations;

public sealed class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.Property(x => x.SessionId).HasMaxLength(100).IsRequired();
        builder.Property(x => x.UserId).HasMaxLength(450);
        builder.Property(x => x.CustomerName).HasMaxLength(150);
        builder.Property(x => x.CustomerPhone).HasMaxLength(32);
        builder.Property(x => x.CustomerEmail).HasMaxLength(200);
        builder.Property(x => x.RecoveryCouponCode).HasMaxLength(60);

        builder.HasIndex(x => x.SessionId).IsUnique();
        builder.HasIndex(x => x.LastActivityAtUtc);

        builder.HasOne(x => x.Coupon)
            .WithMany()
            .HasForeignKey(x => x.CouponId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
