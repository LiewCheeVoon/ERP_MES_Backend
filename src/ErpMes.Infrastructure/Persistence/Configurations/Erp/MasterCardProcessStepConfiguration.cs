using ErpMes.Domain.Erp.MasterCards;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Erp;

internal sealed class MasterCardProcessStepConfiguration : AuditableEntityConfiguration<MasterCardProcessStep>
{
    protected override void ConfigureEntity(EntityTypeBuilder<MasterCardProcessStep> builder)
    {
        builder.ToTable("ERP_MASTER_CARD_PROCESS_STEPS");

        builder.Property(e => e.SortOrder).IsRequired();
        builder.Property(e => e.ProcessCode).IsRequired().HasMaxLength(20);
        builder.Property(e => e.ProcessName).IsRequired().HasMaxLength(200);
        builder.Property(e => e.ProductionUnits).HasPrecision(18, 2);
        builder.Property(e => e.TimeRequiredMin).HasPrecision(18, 2);
        builder.Property(e => e.OperatorNames).HasMaxLength(1000);

        builder
            .HasOne(e => e.Revision)
            .WithMany(revision => revision.Steps)
            .HasForeignKey(e => e.RevisionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(e => e.Process)
            .WithMany()
            .HasForeignKey(e => e.ProcessId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => new { e.RevisionId, e.SortOrder })
            .HasDatabaseName("IX_ERP_MASTER_CARD_PROCESS_STEPS_REVISION_ORDER");

        builder
            .HasIndex(e => e.ProcessId)
            .HasDatabaseName("IX_ERP_MASTER_CARD_PROCESS_STEPS_PROCESS_ID");
    }
}
