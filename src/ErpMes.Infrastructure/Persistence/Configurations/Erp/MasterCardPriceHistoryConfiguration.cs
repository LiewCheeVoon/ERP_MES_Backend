using ErpMes.Domain.Erp.MasterCards;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Erp;

internal sealed class MasterCardPriceHistoryConfiguration
    : AuditableEntityConfiguration<MasterCardPriceHistory>
{
    protected override void ConfigureEntity(EntityTypeBuilder<MasterCardPriceHistory> builder)
    {
        builder.ToTable("ERP_MASTER_CARD_PRICE_HISTORY");

        builder.Property(e => e.PackageCode).IsRequired().HasMaxLength(50);
        builder.Property(e => e.Quantity).HasPrecision(18, 2);
        builder.Property(e => e.PackagePrice).HasPrecision(18, 2);
        builder.Property(e => e.Remarks).HasMaxLength(500);
        builder
            .Property(e => e.CurrencyCode)
            .IsRequired()
            .HasMaxLength(3)
            .HasDefaultValue("MYR");

        builder
            .Property(e => e.ChangeType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder
            .HasOne(e => e.MasterCard)
            .WithMany()
            .HasForeignKey(e => e.MasterCardId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => new { e.MasterCardId, e.CreatedAtUtc })
            .HasDatabaseName("IX_ERP_MASTER_CARD_PRICE_HISTORY_CARD_DATE");
    }
}
