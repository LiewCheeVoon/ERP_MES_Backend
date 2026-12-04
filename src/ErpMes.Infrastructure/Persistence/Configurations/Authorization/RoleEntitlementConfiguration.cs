using ErpMes.Domain.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Authorization;

internal sealed class RoleEntitlementConfiguration : AuditableEntityConfiguration<RoleEntitlement>
{
    protected override void ConfigureEntity(EntityTypeBuilder<RoleEntitlement> builder)
    {
        builder.ToTable("ERP_ROLE_ENTITLEMENTS");

        builder.Property(e => e.IsSeeded).IsRequired().HasDefaultValue(false);

        builder
            .HasOne(e => e.Role)
            .WithMany(r => r.RoleEntitlements)
            .HasForeignKey(e => e.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(e => e.Entitlement)
            .WithMany(e => e.RoleEntitlements)
            .HasForeignKey(e => e.EntitlementId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => new { e.RoleId, e.EntitlementId })
            .IsUnique()
            .HasDatabaseName("IX_ERP_ROLE_ENTITLEMENTS_ROLE_ID_ENTITLEMENT_ID")
            .HasFilter("[IS_DELETED] = 0");

        builder
            .HasIndex(e => e.EntitlementId)
            .HasDatabaseName("IX_ERP_ROLE_ENTITLEMENTS_ENTITLEMENT_ID");
    }
}
