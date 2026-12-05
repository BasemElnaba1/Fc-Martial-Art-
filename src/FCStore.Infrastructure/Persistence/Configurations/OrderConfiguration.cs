using FCStore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FCStore.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property(x => x.OrderNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.UserId).HasMaxLength(450);
        builder.Property(x => x.CustomerFullName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.CustomerPhone).HasMaxLength(32).IsRequired();
        builder.Property(x => x.CustomerSecondaryPhone).HasMaxLength(32);
        builder.Property(x => x.CustomerEmail).HasMaxLength(200);

        builder.Property(x => x.CityOrArea).HasMaxLength(150).IsRequired();
        builder.Property(x => x.StreetAddress).HasMaxLength(400).IsRequired();
        builder.Property(x => x.BuildingFloorApartment).HasMaxLength(200);
        builder.Property(x => x.DeliveryNotes).HasMaxLength(500);

        builder.Property(x => x.Subtotal).HasPrecision(18, 2);
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.ShippingFee).HasPrecision(18, 2);
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);

        builder.Property(x => x.CouponCodeSnapshot).HasMaxLength(60);
        builder.Property(x => x.TransferProofImageUrl).HasMaxLength(500);
        builder.Property(x => x.TransferReferenceNote).HasMaxLength(200);
        builder.Property(x => x.PaymentReviewedByAdminId).HasMaxLength(450);
        builder.Property(x => x.PaymentRejectionReason).HasMaxLength(500);
        builder.Property(x => x.PaymentGatewayName).HasMaxLength(60);
        builder.Property(x => x.PaymentGatewayTransactionId).HasMaxLength(120);
        builder.Property(x => x.PaymentGatewayOrderId).HasMaxLength(120);
        builder.Property(x => x.TrackingNumber).HasMaxLength(120);
        builder.Property(x => x.ExternalShipmentId).HasMaxLength(120);
        builder.Property(x => x.TrackingStatus).HasMaxLength(120);

        builder.HasIndex(x => x.OrderNumber).IsUnique();
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.PaymentStatus);

        builder.HasOne(x => x.Governorate)
            .WithMany()
            .HasForeignKey(x => x.GovernorateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Coupon)
            .WithMany()
            .HasForeignKey(x => x.CouponId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
