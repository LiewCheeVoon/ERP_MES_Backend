using ErpMes.Application.Auth.Models;
using ErpMes.Application.Authorization;
using ErpMes.Application.Common.Exceptions;
using ErpMes.Domain.Auth;
using ErpMes.Testing;
using ErpMes.Testing.Database;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ErpMes.Application.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class AuthServiceTests(SqlServerFixture fixture) : DatabaseTestBase(fixture)
{
    [Fact]
    public async Task Login_ValidCredentials_CreatesSessionAndReturnsClaims()
    {
        await using var context = Fixture.CreateContext();
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        var result = await auth.LoginAsync(
            Login(TestOptions.AdminUserName, TestOptions.AdminPassword),
            "127.0.0.1"
        );

        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.Equal(
            InitialTime.UtcDateTime.AddMinutes(TestOptions.Auth().SessionLifetimeMinutes),
            result.SessionExpiresAtUtc
        );

        Assert.Contains(Roles.Admin, result.User.Roles);
        Assert.Contains(Entitlements.ProductsRead, result.User.Entitlements);
        Assert.Contains("erp", result.User.Applications);
        Assert.Contains("mes", result.User.Applications);

        var session = await context.UserSessions.SingleAsync();
        Assert.Equal("127.0.0.1", session.CreatedByIp);
        Assert.Null(session.RevokedAtUtc);
    }

    [Fact]
    public async Task Login_FailedAttempts_LocksAccountUntilWindowExpires()
    {
        await using var context = Fixture.CreateContext();
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);
        var wrong = Login(TestOptions.AdminUserName, "wrong-password");

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await Assert.ThrowsAsync<UnauthorizedException>(() =>
                auth.LoginAsync(wrong, null)
            );
        }

        var user = await context.Users.SingleAsync(u =>
            u.NormalizedUserName == TestOptions.AdminUserName.ToUpperInvariant()
        );

        Assert.NotNull(user.LockoutEndUtc);
        Assert.Equal(InitialTime.UtcDateTime.AddMinutes(15), user.LockoutEndUtc);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            auth.LoginAsync(Login(TestOptions.AdminUserName, TestOptions.AdminPassword), null)
        );

        TimeProvider.Advance(TimeSpan.FromMinutes(16));

        var result = await auth.LoginAsync(
            Login(TestOptions.AdminUserName, TestOptions.AdminPassword),
            null
        );

        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.Null(user.LockoutEndUtc);
    }

    [Fact]
    public async Task Login_InactiveUser_IsRejected()
    {
        await using var context = Fixture.CreateContext();
        var user = await context.Users.SingleAsync(u =>
            u.NormalizedUserName == TestOptions.AdminUserName.ToUpperInvariant()
        );

        user.IsActive = false;
        await context.SaveChangesAsync();

        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            auth.LoginAsync(
                Login(TestOptions.AdminUserName, TestOptions.AdminPassword),
                null
            )
        );
    }

    [Fact]
    public async Task Refresh_RotatesTokenWithinSameSession()
    {
        await using var context = Fixture.CreateContext();
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        var login = await auth.LoginAsync(
            Login(TestOptions.AdminUserName, TestOptions.AdminPassword),
            null
        );

        var firstRefresh = await auth.RefreshAsync(login.RefreshToken, null);
        var secondRefresh = await auth.RefreshAsync(firstRefresh.RefreshToken, null);

        Assert.NotEqual(login.RefreshToken, firstRefresh.RefreshToken);
        Assert.NotEqual(firstRefresh.RefreshToken, secondRefresh.RefreshToken);
        Assert.Equal(login.SessionExpiresAtUtc, firstRefresh.SessionExpiresAtUtc);
        Assert.Equal(login.SessionExpiresAtUtc, secondRefresh.SessionExpiresAtUtc);
    }

    [Fact]
    public async Task Refresh_AfterSessionExpiry_IsRejectedAndRevokesSession()
    {
        await using var context = Fixture.CreateContext();
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        var login = await auth.LoginAsync(
            Login(TestOptions.AdminUserName, TestOptions.AdminPassword),
            null
        );

        TimeProvider.Advance(TimeSpan.FromMinutes(TestOptions.Auth().SessionLifetimeMinutes + 1));

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            auth.RefreshAsync(login.RefreshToken, null)
        );

        context.ChangeTracker.Clear();
        var session = await context.UserSessions.SingleAsync();

        Assert.NotNull(session.RevokedAtUtc);
        Assert.Equal("Expired.", session.RevocationReason);
    }

    [Fact]
    public async Task Refresh_ReusingRotatedToken_RevokesAllSessions()
    {
        await using var context = Fixture.CreateContext();
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        var login = await auth.LoginAsync(
            Login(TestOptions.AdminUserName, TestOptions.AdminPassword),
            null
        );

        var refreshed = await auth.RefreshAsync(login.RefreshToken, null);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            auth.RefreshAsync(login.RefreshToken, null)
        );

        context.ChangeTracker.Clear();
        var sessions = await context.UserSessions.ToListAsync();
        Assert.NotEmpty(sessions);
        Assert.All(sessions, session => Assert.NotNull(session.RevokedAtUtc));

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            auth.RefreshAsync(refreshed.RefreshToken, null)
        );
    }

    [Fact]
    public async Task Logout_RevokesOnlyTheCurrentSession()
    {
        await using var context = Fixture.CreateContext();
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        var loginA = await auth.LoginAsync(
            Login(TestOptions.AdminUserName, TestOptions.AdminPassword),
            null
        );

        var loginB = await auth.LoginAsync(
            Login(TestOptions.AdminUserName, TestOptions.AdminPassword),
            null
        );

        await auth.LogoutAsync(loginA.RefreshToken, "127.0.0.1");

        context.ChangeTracker.Clear();
        var sessions = await context.UserSessions.OrderBy(s => s.Id).ToListAsync();

        Assert.Equal(2, sessions.Count);
        Assert.Equal(1, sessions.Count(s => s.RevokedAtUtc is not null));
        Assert.Equal("Logout.", sessions[0].RevocationReason);

        var refreshedB = await auth.RefreshAsync(loginB.RefreshToken, null);
        Assert.False(string.IsNullOrWhiteSpace(refreshedB.AccessToken));
    }

    [Fact]
    public async Task LogoutAll_RevokesEverySession()
    {
        await using var context = Fixture.CreateContext();
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        var loginA = await auth.LoginAsync(
            Login(TestOptions.AdminUserName, TestOptions.AdminPassword),
            null
        );

        var loginB = await auth.LoginAsync(
            Login(TestOptions.AdminUserName, TestOptions.AdminPassword),
            null
        );

        var userId = await GetUserIdAsync(context, TestOptions.AdminUserName);
        await auth.LogoutAllAsync(userId, "127.0.0.1");

        context.ChangeTracker.Clear();
        var sessions = await context.UserSessions.ToListAsync();

        Assert.Equal(2, sessions.Count);
        Assert.All(sessions, session => Assert.NotNull(session.RevokedAtUtc));
        Assert.All(sessions, session => Assert.Equal("Logout all devices.", session.RevocationReason));

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            auth.RefreshAsync(loginA.RefreshToken, null)
        );
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            auth.RefreshAsync(loginB.RefreshToken, null)
        );
    }

    [Fact]
    public async Task GetUser_InactiveApplicationAndEntitlement_AreExcluded()
    {
        await using var context = Fixture.CreateContext();
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);
        var userId = await GetUserIdAsync(context, TestOptions.AdminUserName);

        var initial = await auth.GetUserAsync(userId);
        Assert.NotNull(initial);
        Assert.Contains("erp", initial.Applications);
        Assert.Contains(Entitlements.ProductsRead, initial.Entitlements);

        var erp = await context.Applications.SingleAsync(application => application.Code == "erp");
        erp.IsActive = false;
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var withoutErp = await auth.GetUserAsync(userId);
        Assert.NotNull(withoutErp);
        Assert.DoesNotContain("erp", withoutErp.Applications);
        Assert.DoesNotContain(
            withoutErp.Entitlements,
            entitlement => entitlement.StartsWith("erp.", StringComparison.Ordinal)
        );
        Assert.Contains("mes", withoutErp.Applications);

        var erpAgain = await context.Applications.SingleAsync(application =>
            application.Code == "erp"
        );
        erpAgain.IsActive = true;
        var productsRead = await context.Entitlements.SingleAsync(entitlement =>
            entitlement.Code == Entitlements.ProductsRead
        );
        productsRead.IsActive = false;
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var withoutProducts = await auth.GetUserAsync(userId);
        Assert.NotNull(withoutProducts);
        Assert.DoesNotContain(Entitlements.ProductsRead, withoutProducts.Entitlements);
    }

    [Fact]
    public async Task Refresh_InactiveUser_IsRejected()
    {
        await using var context = Fixture.CreateContext();
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        var login = await auth.LoginAsync(
            Login(TestOptions.AdminUserName, TestOptions.AdminPassword),
            null
        );

        var user = await context.Users.SingleAsync(u =>
            u.NormalizedUserName == TestOptions.AdminUserName.ToUpperInvariant()
        );
        user.IsActive = false;
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            auth.RefreshAsync(login.RefreshToken, null)
        );
    }

    [Fact]
    public async Task IsSessionActive_ReturnsTrueForActiveSession()
    {
        await using var context = Fixture.CreateContext();
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        await auth.LoginAsync(Login(TestOptions.AdminUserName, TestOptions.AdminPassword), null);

        var userId = await GetUserIdAsync(context, TestOptions.AdminUserName);
        var sessionId = await context.UserSessions.Select(session => session.Id).SingleAsync();

        Assert.True(await auth.IsSessionActiveAsync(sessionId, userId));
    }

    [Fact]
    public async Task IsSessionActive_ReturnsFalseAfterLogout()
    {
        await using var context = Fixture.CreateContext();
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        var login = await auth.LoginAsync(
            Login(TestOptions.AdminUserName, TestOptions.AdminPassword),
            null
        );

        var userId = await GetUserIdAsync(context, TestOptions.AdminUserName);
        var sessionId = await context.UserSessions.Select(session => session.Id).SingleAsync();

        await auth.LogoutAsync(login.RefreshToken, null);

        Assert.False(await auth.IsSessionActiveAsync(sessionId, userId));
    }

    [Fact]
    public async Task IsSessionActive_ReturnsFalseForAnotherUser()
    {
        await using var context = Fixture.CreateContext();
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        await auth.LoginAsync(Login(TestOptions.AdminUserName, TestOptions.AdminPassword), null);

        var sessionId = await context.UserSessions.Select(session => session.Id).SingleAsync();
        var viewerId = await GetUserIdAsync(context, TestOptions.ViewerUserName);

        Assert.False(await auth.IsSessionActiveAsync(sessionId, viewerId));
    }

    [Fact]
    public async Task IsSessionActive_ReturnsFalseAfterSessionExpires()
    {
        await using var context = Fixture.CreateContext();
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        await auth.LoginAsync(Login(TestOptions.AdminUserName, TestOptions.AdminPassword), null);

        var userId = await GetUserIdAsync(context, TestOptions.AdminUserName);
        var sessionId = await context.UserSessions.Select(session => session.Id).SingleAsync();

        TimeProvider.Advance(TimeSpan.FromMinutes(TestOptions.Auth().SessionLifetimeMinutes + 1));

        Assert.False(await auth.IsSessionActiveAsync(sessionId, userId));
    }

    private static LoginRequest Login(string userName, string password) =>
        new() { UserName = userName, Password = password };
}
