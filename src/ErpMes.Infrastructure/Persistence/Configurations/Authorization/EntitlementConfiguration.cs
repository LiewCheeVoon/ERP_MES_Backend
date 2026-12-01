using ErpMes.Domain.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Authorization;

internal sealed class EntitlementConfiguration : AuditableEntityConfiguration<Entitlement>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Entitlement> builder)
    {
        builder.ToTable("ERP_ENTITLEMENTS");

        builder.Property(e => e.Code).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Description).HasMaxLength(1000);
        builder.Property(e => e.IsActive).IsRequired().HasDefaultValue(true);

        builder
            .HasOne(e => e.ApplicationModule)
            .WithMany(a => a.Entitlements)
            .HasForeignKey(e => e.ApplicationModuleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => e.Code)
            .IsUnique()
            .HasDatabaseName("IX_ERP_ENTITLEMENTS_CODE")
            .HasFilter("[IS_DELETED] = 0");

        builder
            .HasIndex(e => e.ApplicationModuleId)
            .HasDatabaseName("IX_ERP_ENTITLEMENTS_APPLICATION_MODULE_ID");
    }
}
