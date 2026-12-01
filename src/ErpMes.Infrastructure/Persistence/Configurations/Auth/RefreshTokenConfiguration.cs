using ErpMes.Domain.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Auth;

internal sealed class RefreshTokenConfiguration : AuditableEntityConfiguration<RefreshToken>
{
    protected override void ConfigureEntity(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("ERP_REFRESH_TOKENS");

        builder.Property(e => e.TokenHash).IsRequired().HasMaxLength(128);
        builder.Property(e => e.ExpiresAtUtc).IsRequired();
        builder.Property(e => e.CreatedByIp).HasMaxLength(64);
        builder.Property(e => e.RevokedByIp).HasMaxLength(64);
        builder.Property(e => e.RevocationReason).HasMaxLength(200);
        builder.Property(e => e.ReplacedByTokenHash).HasMaxLength(128);

        builder
            .HasOne(e => e.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(e => e.Session)
            .WithMany(s => s.RefreshTokens)
            .HasForeignKey(e => e.SessionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => e.TokenHash)
            .IsUnique()
            .HasDatabaseName("IX_ERP_REFRESH_TOKENS_TOKEN_HASH")
            .HasFilter("[IS_DELETED] = 0");

        builder.HasIndex(e => e.UserId).HasDatabaseName("IX_ERP_REFRESH_TOKENS_USER_ID");

        builder
            .HasIndex(e => e.SessionId)
            .HasDatabaseName("IX_ERP_REFRESH_TOKENS_SESSION_ID");
    }
}
