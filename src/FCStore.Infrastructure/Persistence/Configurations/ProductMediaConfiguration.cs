using FCStore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FCStore.Infrastructure.Persistence.Configurations;

public sealed class ProductMediaConfiguration : IEntityTypeConfiguration<ProductMedia>
{
    public void Configure(EntityTypeBuilder<ProductMedia> builder)
    {
        builder.Property(x => x.Url).HasMaxLength(500).IsRequired();
        builder.Property(x => x.AltText).HasMaxLength(200);

        builder.HasOne(x => x.Product)
            .WithMany(p => p.Media)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
