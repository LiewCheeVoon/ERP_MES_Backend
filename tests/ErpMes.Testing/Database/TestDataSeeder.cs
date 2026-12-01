using ErpMes.Domain.Auth;
using ErpMes.Infrastructure.Persistence;
using ErpMes.Infrastructure.Persistence.Seed;
using ErpMes.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ErpMes.Testing.Database;

public static class TestDataSeeder
{
    public static async Task SeedAsync(
        string connectionString,
        CancellationToken cancellationToken = default
    )
    {
        await using var context = DatabaseFactory.CreateContext(connectionString);
        var passwordHasher = new IdentityPasswordHasher();

        var seeder = new AuthSeeder(
            context,
            passwordHasher,
            Options.Create(TestOptions.Seed()),
            NullLogger<AuthSeeder>.Instance
        );

        await seeder.SeedAsync(cancellationToken);

        var viewerRole = await context.Roles.SingleAsync(
            role => role.NormalizedName == "VIEWER",
            cancellationToken
        );

        var normalizedViewerName = TestOptions.ViewerUserName.ToUpperInvariant();

        if (
            await context.Users.AnyAsync(
                user => user.NormalizedUserName == normalizedViewerName,
                cancellationToken
            )
        )
        {
            return;
        }

        var viewer = new AppUser
        {
            UserName = TestOptions.ViewerUserName,
            NormalizedUserName = normalizedViewerName,
            Email = "viewer@erpmes.local",
            NormalizedEmail = "VIEWER@ERPMES.LOCAL",
            DisplayName = "Viewer",
            SecurityStamp = Guid.NewGuid().ToString("N"),
            IsActive = true,
        };

        viewer.PasswordHash = passwordHasher.HashPassword(viewer, TestOptions.ViewerPassword);

        context.Users.Add(viewer);
        await context.SaveChangesAsync(cancellationToken);

        context.UserRoles.Add(new AppUserRole { UserId = viewer.Id, RoleId = viewerRole.Id });
        await context.SaveChangesAsync(cancellationToken);
    }
}
