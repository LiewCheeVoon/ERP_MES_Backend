using ErpMes.Domain.Mes.Processes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Mes;

internal sealed class ProcessOperatorConfiguration : AuditableEntityConfiguration<ProcessOperator>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ProcessOperator> builder)
    {
        builder.ToTable("MES_PROCESS_OPERATORS");

        builder.Property(e => e.SortOrder).IsRequired();

        builder
            .HasOne(e => e.Process)
            .WithMany(process => process.Operators)
            .HasForeignKey(e => e.ProcessId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(e => e.Operator)
            .WithMany()
            .HasForeignKey(e => e.OperatorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => new { e.ProcessId, e.OperatorId })
            .IsUnique()
            .HasDatabaseName("UX_MES_PROCESS_OPERATORS_PROCESS_OPERATOR")
            .HasFilter("[IS_DELETED] = 0");

        builder
            .HasIndex(e => e.ProcessId)
            .HasDatabaseName("IX_MES_PROCESS_OPERATORS_PROCESS_ID");

        builder
            .HasIndex(e => e.OperatorId)
            .HasDatabaseName("IX_MES_PROCESS_OPERATORS_OPERATOR_ID");
    }
}
