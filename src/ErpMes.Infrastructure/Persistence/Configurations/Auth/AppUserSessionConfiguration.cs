using ErpMes.Domain.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Auth;

internal sealed class AppUserSessionConfiguration : AuditableEntityConfiguration<AppUserSession>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AppUserSession> builder)
    {
        builder.ToTable("ERP_USER_SESSIONS");

        builder.Property(e => e.ExpiresAtUtc).IsRequired();
        builder.Property(e => e.CreatedByIp).HasMaxLength(64);
        builder.Property(e => e.RevokedByIp).HasMaxLength(64);
        builder.Property(e => e.RevocationReason).HasMaxLength(200);

        builder
            .HasOne(e => e.User)
            .WithMany(u => u.Sessions)
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => e.UserId)
            .HasDatabaseName("IX_ERP_USER_SESSIONS_USER_ID");

        builder
            .HasIndex(e => new { e.UserId, e.RevokedAtUtc })
            .HasDatabaseName("IX_ERP_USER_SESSIONS_USER_ID_REVOKED_AT_UTC");

        builder
            .HasIndex(e => e.ExpiresAtUtc)
            .HasDatabaseName("IX_ERP_USER_SESSIONS_EXPIRES_AT_UTC");
    }
}
