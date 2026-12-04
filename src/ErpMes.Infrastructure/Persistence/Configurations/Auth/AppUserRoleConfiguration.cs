using ErpMes.Domain.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Auth;

internal sealed class AppUserRoleConfiguration : AuditableEntityConfiguration<AppUserRole>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AppUserRole> builder)
    {
        builder.ToTable("ERP_USER_ROLES");

        builder.Property(e => e.IsSeeded).IsRequired().HasDefaultValue(false);

        builder
            .HasOne(e => e.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(e => e.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(e => e.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => new { e.UserId, e.RoleId })
            .IsUnique()
            .HasDatabaseName("IX_ERP_USER_ROLES_USER_ID_ROLE_ID")
            .HasFilter("[IS_DELETED] = 0");

        builder.HasIndex(e => e.RoleId).HasDatabaseName("IX_ERP_USER_ROLES_ROLE_ID");
    }
}
