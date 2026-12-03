using ErpMes.Domain.Erp.MasterCards;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Erp;

internal sealed class UomConfiguration : AuditableEntityConfiguration<Uom>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Uom> builder)
    {
        builder.ToTable("ERP_MASTER_CARD_UOMS");

        builder.Property(e => e.Code).IsRequired().HasMaxLength(20);

        builder
            .HasIndex(e => e.Code)
            .IsUnique()
            .HasDatabaseName("IX_ERP_MASTER_CARD_UOMS_CODE")
            .HasFilter("[IS_DELETED] = 0");
    }
}
