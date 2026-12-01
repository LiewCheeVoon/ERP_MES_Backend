using ErpMes.Domain.Mes.Processes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Mes;

internal sealed class OperatorConfiguration : AuditableEntityConfiguration<Operator>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Operator> builder)
    {
        builder.ToTable("MES_OPERATORS");

        builder.Property(e => e.OperatorCode).IsRequired().HasMaxLength(20);
        builder.Property(e => e.OperatorName).IsRequired().HasMaxLength(200);
        builder.Property(e => e.IsActive).IsRequired().HasDefaultValue(true);

        builder
            .HasIndex(e => e.OperatorCode)
            .IsUnique()
            .HasDatabaseName("IX_MES_OPERATORS_OPERATOR_CODE")
            .HasFilter("[IS_DELETED] = 0");

        builder.HasIndex(e => e.OperatorName).HasDatabaseName("IX_MES_OPERATORS_OPERATOR_NAME");
    }
}
