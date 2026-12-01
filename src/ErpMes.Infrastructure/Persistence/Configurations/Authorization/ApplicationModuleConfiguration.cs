using ErpMes.Domain.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Authorization;

internal sealed class ApplicationModuleConfiguration
    : AuditableEntityConfiguration<ApplicationModule>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ApplicationModule> builder)
    {
        builder.ToTable("ERP_APPLICATIONS");

        builder.Property(e => e.Code).IsRequired().HasMaxLength(50);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Description).HasMaxLength(1000);
        builder.Property(e => e.IsActive).IsRequired().HasDefaultValue(true);

        builder
            .HasIndex(e => e.Code)
            .IsUnique()
            .HasDatabaseName("IX_ERP_APPLICATIONS_CODE")
            .HasFilter("[IS_DELETED] = 0");
    }
}
