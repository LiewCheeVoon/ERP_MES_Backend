using ErpMes.Domain.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Auth;

internal sealed class AccessAuditEntryConfiguration : IEntityTypeConfiguration<AccessAuditEntry>
{
    public void Configure(EntityTypeBuilder<AccessAuditEntry> builder)
    {
        builder.ToTable("ERP_ACCESS_AUDIT");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityColumn();

        builder.Property(e => e.Action).IsRequired().HasMaxLength(100);
        builder.Property(e => e.ActorUserName).HasMaxLength(200);
        builder.Property(e => e.TargetType).IsRequired().HasMaxLength(50);
        builder.Property(e => e.TargetKey).HasMaxLength(200);
        builder.Property(e => e.Reason).HasMaxLength(1000);
        builder.Property(e => e.DetailsJson).HasColumnType("nvarchar(max)");
        builder.Property(e => e.OccurredAtUtc).IsRequired();

        builder
            .HasIndex(e => e.OccurredAtUtc)
            .HasDatabaseName("IX_ERP_ACCESS_AUDIT_OCCURRED_AT_UTC");

        builder
            .HasIndex(e => new { e.TargetType, e.TargetKey })
            .HasDatabaseName("IX_ERP_ACCESS_AUDIT_TARGET");
    }
}
