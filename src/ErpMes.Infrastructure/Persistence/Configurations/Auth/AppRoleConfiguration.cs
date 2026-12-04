using ErpMes.Domain.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Auth;

internal sealed class AppRoleConfiguration : AuditableEntityConfiguration<AppRole>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AppRole> builder)
    {
        builder.ToTable("ERP_ROLES");

        builder.Property(e => e.Name).IsRequired().HasMaxLength(100);
        builder.Property(e => e.NormalizedName).IsRequired().HasMaxLength(100);
        builder.Property(e => e.Description).HasMaxLength(1000);
        builder.Property(e => e.ConcurrencyStamp).IsRequired().HasMaxLength(32);

        builder
            .HasIndex(e => e.NormalizedName)
            .IsUnique()
            .HasDatabaseName("IX_ERP_ROLES_NORMALIZED_NAME")
            .HasFilter("[IS_DELETED] = 0");
    }
}
