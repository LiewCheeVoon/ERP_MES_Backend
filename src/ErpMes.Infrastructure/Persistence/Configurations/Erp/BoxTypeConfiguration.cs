using ErpMes.Domain.Erp.MasterCards;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Erp;

internal sealed class BoxTypeConfiguration : AuditableEntityConfiguration<BoxType>
{
    protected override void ConfigureEntity(EntityTypeBuilder<BoxType> builder)
    {
        builder.ToTable("ERP_MASTER_CARD_BOX_TYPES");

        builder.Property(e => e.Code).IsRequired().HasMaxLength(20);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);

        builder
            .HasIndex(e => e.Code)
            .IsUnique()
            .HasDatabaseName("IX_ERP_MASTER_CARD_BOX_TYPES_CODE")
            .HasFilter("[IS_DELETED] = 0");
    }
}
