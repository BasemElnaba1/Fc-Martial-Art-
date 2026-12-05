using FCStore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FCStore.Infrastructure.Persistence.Configurations;

public sealed class CustomerReviewConfiguration : IEntityTypeConfiguration<CustomerReview>
{
    public void Configure(EntityTypeBuilder<CustomerReview> builder)
    {
        builder.Property(x => x.CustomerName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.CustomerCity).HasMaxLength(100);
        builder.Property(x => x.Title).HasMaxLength(160);
        builder.Property(x => x.Comment).HasMaxLength(1500).IsRequired();
        builder.Property(x => x.PhotoUrl).HasMaxLength(500);

        builder.HasOne(x => x.Product)
            .WithMany(p => p.Reviews)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
