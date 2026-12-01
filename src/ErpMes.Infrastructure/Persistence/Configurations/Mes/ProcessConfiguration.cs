using ErpMes.Domain.Mes.Processes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Mes;

internal sealed class ProcessConfiguration : AuditableEntityConfiguration<Process>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Process> builder)
    {
        builder.ToTable("MES_PROCESSES");

        builder.Property(e => e.ProcessCode).IsRequired().HasMaxLength(20);
        builder.Property(e => e.ProcessName).IsRequired().HasMaxLength(200);
        builder.Property(e => e.ProcessDescription).HasMaxLength(500);

        builder.Property(e => e.ProductionUnits).HasPrecision(18, 2);
        builder.Property(e => e.TimeRequiredMin).HasPrecision(18, 2);
        builder.Property(e => e.SetupRequired).IsRequired().HasDefaultValue(false);
        builder.Property(e => e.SettingTimeMin).HasPrecision(18, 2);

        builder
            .HasIndex(e => e.ProcessCode)
            .IsUnique()
            .HasDatabaseName("IX_MES_PROCESSES_PROCESS_CODE")
            .HasFilter("[IS_DELETED] = 0");

        builder.HasIndex(e => e.ProcessName).HasDatabaseName("IX_MES_PROCESSES_PROCESS_NAME");
    }
}
