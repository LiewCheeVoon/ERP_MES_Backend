using ErpMes.Domain.Erp.MasterCards;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Erp;

internal sealed class MasterCardConfiguration : AuditableEntityConfiguration<MasterCard>
{
    protected override void ConfigureEntity(EntityTypeBuilder<MasterCard> builder)
    {
        builder.ToTable("ERP_MASTER_CARDS");

        builder.Property(e => e.MasterCardCode).IsRequired().HasMaxLength(30);
        builder.Property(e => e.IsActive).IsRequired().HasDefaultValue(true);

        builder
            .HasOne(e => e.Customer)
            .WithMany()
            .HasForeignKey(e => e.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => e.MasterCardCode)
            .IsUnique()
            .HasDatabaseName("IX_ERP_MASTER_CARDS_MASTER_CARD_CODE")
            .HasFilter("[IS_DELETED] = 0");

        builder
            .HasIndex(e => e.CustomerId)
            .HasDatabaseName("IX_ERP_MASTER_CARDS_CUSTOMER_ID");

        builder
            .HasIndex(e => e.IsActive)
            .HasDatabaseName("IX_ERP_MASTER_CARDS_IS_ACTIVE");
    }
}
