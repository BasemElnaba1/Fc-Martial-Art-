using FCStore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FCStore.Infrastructure.Persistence.Configurations;

public sealed class WhatsAppLogConfiguration : IEntityTypeConfiguration<WhatsAppLog>
{
    public void Configure(EntityTypeBuilder<WhatsAppLog> builder)
    {
        builder.Property(x => x.RecipientPhone).HasMaxLength(32).IsRequired();
        builder.Property(x => x.TemplateName).HasMaxLength(120);
        builder.Property(x => x.ProviderMessageId).HasMaxLength(160);
        builder.Property(x => x.ErrorMessage).HasMaxLength(1000);

        builder.HasIndex(x => x.RecipientPhone);
    }
}
