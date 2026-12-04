using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using ErpMes.Application.Common.Exceptions;
using ErpMes.Infrastructure.Persistence;
using ErpMes.Infrastructure.Security;
using ErpMes.Testing;
using ErpMes.Testing.Database;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ErpMes.Application.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class UserAdminServiceTests(SqlServerFixture fixture) : DatabaseTestBase(fixture)
{
    [Fact]
    public async Task CreateUser_SetsMustChangePasswordRolesAndAccess()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);
        var viewerRoleId = await GetRoleIdAsync(context, Roles.Viewer);

        var created = await service.CreateUserAsync(
            new CreateUserRequest
            {
                UserName = "jdoe",
                DisplayName = "Jane Doe",
                ShortName = "JD",
                ContactNumber = "+60 12-345 6789",
                Email = "jane@example.com",
                InitialPassword = "ChangeMe!123",
                RoleIds = [viewerRoleId],
            }
        );

        Assert.Equal("jdoe", created.UserName);
        Assert.Equal("JD", created.ShortName);
        Assert.Equal("+60 12-345 6789", created.ContactNumber);
        Assert.True(created.MustChangePassword);
        Assert.Contains(created.Roles, role => role.Name == Roles.Viewer);
        Assert.Contains(
            created.EffectiveAccess.SelectMany(application => application.Entitlements),
            entitlement => entitlement.Code == Entitlements.MasterCardsRead
        );
    }

    [Fact]
    public async Task CreateUser_RejectsDuplicateUserNameOrEmail()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);

        await service.CreateUserAsync(
            new CreateUserRequest
            {
                UserName = "jdoe",
                DisplayName = "Jane Doe",
                Email = "jane@example.com",
                InitialPassword = "ChangeMe!123",
            }
        );

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateUserAsync(
                new CreateUserRequest
                {
                    UserName = "JDOE",
                    DisplayName = "Duplicate",
                    InitialPassword = "ChangeMe!123",
                }
            )
        );

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateUserAsync(
                new CreateUserRequest
                {
                    UserName = "janed",
                    DisplayName = "Jane Duplicate",
                    Email = "JANE@example.com",
                    InitialPassword = "ChangeMe!123",
                }
            )
        );
    }

    [Fact]
    public async Task UpdateUser_RejectsStaleConcurrencyStamp()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);

        var created = await service.CreateUserAsync(
            new CreateUserRequest
            {
                UserName = "jdoe",
                DisplayName = "Jane Doe",
                InitialPassword = "ChangeMe!123",
            }
        );

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.UpdateUserAsync(
                created.Id,
                new UpdateUserRequest
                {
                    DisplayName = "Changed",
                    ConcurrencyStamp = "00000000000000000000000000000000",
                }
            )
        );
    }

    [Fact]
    public async Task ReplaceUserRoles_RevokesSessions()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        var plannerRoleId = await GetRoleIdAsync(context, Roles.Planner);
        var viewerRoleId = await GetRoleIdAsync(context, Roles.Viewer);

        var created = await service.CreateUserAsync(
            new CreateUserRequest
            {
                UserName = "jdoe",
                DisplayName = "Jane Doe",
                InitialPassword = "ChangeMe!123",
                RoleIds = [viewerRoleId],
            }
        );

        await auth.LoginAsync(
            new ErpMes.Application.Auth.Models.LoginRequest
            {
                UserName = "jdoe",
                Password = "ChangeMe!123",
            },
            null
        );

        await service.ReplaceUserRolesAsync(
            created.Id,
            new UpdateUserRolesRequest { RoleIds = [plannerRoleId] }
        );

        context.ChangeTracker.Clear();
        var session = await context.UserSessions.SingleAsync();
        Assert.NotNull(session.RevokedAtUtc);
        Assert.Equal("User roles changed.", session.RevocationReason);
    }

    [Fact]
    public async Task SetUserStatus_CannotSuspendLastActiveAdmin()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);
        var adminId = await GetUserIdAsync(context, TestOptions.AdminUserName);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.SetUserStatusAsync(
                adminId,
                new UpdateUserStatusRequest { IsActive = false }
            )
        );
    }

    [Fact]
    public async Task ReplaceUserRoles_CannotRemoveAdminFromLastAdmin()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);
        var adminId = await GetUserIdAsync(context, TestOptions.AdminUserName);
        var viewerRoleId = await GetRoleIdAsync(context, Roles.Viewer);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.ReplaceUserRolesAsync(
                adminId,
                new UpdateUserRolesRequest { RoleIds = [viewerRoleId] }
            )
        );
    }

    [Fact]
    public async Task SuspendUser_RevokesSessionsAndRejectsLogin()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        var created = await service.CreateUserAsync(
            new CreateUserRequest
            {
                UserName = "jdoe",
                DisplayName = "Jane Doe",
                InitialPassword = "ChangeMe!123",
            }
        );

        var login = await auth.LoginAsync(
            new ErpMes.Application.Auth.Models.LoginRequest
            {
                UserName = "jdoe",
                Password = "ChangeMe!123",
            },
            null
        );

        await service.SetUserStatusAsync(
            created.Id,
            new UpdateUserStatusRequest { IsActive = false, Reason = "Offboarded." }
        );

        context.ChangeTracker.Clear();

        var session = await context.UserSessions.SingleAsync();
        Assert.NotNull(session.RevokedAtUtc);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            auth.RefreshAsync(login.RefreshToken, null)
        );
    }

    private async Task<int> GetRoleIdAsync(ErpMesDbContext context, string name) =>
        await context
            .Roles.Where(role => role.NormalizedName == name.ToUpperInvariant())
            .Select(role => role.Id)
            .SingleAsync();

    private UserAdminService CreateService(ErpMesDbContext context) =>
        new(context, new IdentityPasswordHasher(), new TestCurrentUserService(), TimeProvider);
}
