using ErpMes.Domain.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Auth;

internal sealed class AppUserConfiguration : AuditableEntityConfiguration<AppUser>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AppUser> builder)
    {
        builder.ToTable("ERP_USERS");

        builder.Property(e => e.UserName).IsRequired().HasMaxLength(100);
        builder.Property(e => e.NormalizedUserName).IsRequired().HasMaxLength(100);
        builder.Property(e => e.Email).HasMaxLength(256);
        builder.Property(e => e.NormalizedEmail).HasMaxLength(256);
        builder.Property(e => e.DisplayName).IsRequired().HasMaxLength(200);
        builder.Property(e => e.PasswordHash).IsRequired().HasMaxLength(500);
        builder.Property(e => e.SecurityStamp).IsRequired().HasMaxLength(100);
        builder.Property(e => e.ShortName).HasMaxLength(100);
        builder.Property(e => e.ContactNumber).HasMaxLength(50);
        builder.Property(e => e.MustChangePassword).IsRequired().HasDefaultValue(false);
        builder.Property(e => e.ConcurrencyStamp).IsRequired().HasMaxLength(32);
        builder.Property(e => e.IsActive).IsRequired().HasDefaultValue(true);
        builder.Property(e => e.AccessFailedCount).IsRequired().HasDefaultValue(0);

        builder
            .HasIndex(e => e.NormalizedUserName)
            .IsUnique()
            .HasDatabaseName("IX_ERP_USERS_NORMALIZED_USER_NAME")
            .HasFilter("[IS_DELETED] = 0");

        builder
            .HasIndex(e => e.NormalizedEmail)
            .IsUnique()
            .HasDatabaseName("IX_ERP_USERS_NORMALIZED_EMAIL")
            .HasFilter("[IS_DELETED] = 0 AND [NORMALIZED_EMAIL] IS NOT NULL");

        builder.HasIndex(e => e.IsActive).HasDatabaseName("IX_ERP_USERS_IS_ACTIVE");
    }
}
