using ErpMes.Domain.Erp.MasterCards;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Erp;

internal sealed class MasterCardPriceConfiguration : AuditableEntityConfiguration<MasterCardPrice>
{
    protected override void ConfigureEntity(EntityTypeBuilder<MasterCardPrice> builder)
    {
        builder.ToTable("ERP_MASTER_CARD_PRICES");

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
            .HasOne(e => e.MasterCard)
            .WithMany(card => card.Prices)
            .HasForeignKey(e => e.MasterCardId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => new { e.MasterCardId, e.PackageCode, e.Quantity })
            .IsUnique()
            .HasDatabaseName("UX_ERP_MASTER_CARD_PRICES_CARD_PACKAGE_QUANTITY")
            .HasFilter("[IS_DELETED] = 0");

        builder
            .HasIndex(e => e.MasterCardId)
            .HasDatabaseName("IX_ERP_MASTER_CARD_PRICES_MASTER_CARD_ID");
    }
}
