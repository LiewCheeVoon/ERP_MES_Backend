using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ErpMes.Application.Auth.Models;
using ErpMes.Application.Authorization;
using ErpMes.Testing;
using ErpMes.Testing.Database;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ErpMes.API.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class AuthEndpointsTests(SqlServerFixture fixture) : ApiTestBase(fixture)
{
    [Fact]
    public async Task Login_ReturnsTokenSessionExpiryAndHttpOnlyCookie()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var response = await LoginRawAsync(
            client,
            TestOptions.AdminUserName,
            TestOptions.AdminPassword
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
        Assert.True(login.SessionExpiresAtUtc > DateTime.UtcNow.AddHours(3));

        var setCookie = response
            .Headers.GetValues("Set-Cookie")
            .Single(header => header.StartsWith(RefreshCookieName + "=", StringComparison.Ordinal))
            .ToLowerInvariant();

        Assert.Contains("httponly", setCookie);
        Assert.Contains("path=/api/auth", setCookie);
        Assert.Contains("samesite=lax", setCookie);
    }

    [Fact]
    public async Task Me_RequiresTokenAndReturnsClaims()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var anonymous = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var login = await LoginAsync(
            client,
            TestOptions.AdminUserName,
            TestOptions.AdminPassword
        );

        Authorize(client, login.AccessToken);

        var me = await client.GetFromJsonAsync<AuthUserDto>("/api/auth/me");

        Assert.NotNull(me);
        Assert.Equal(TestOptions.AdminUserName, me.UserName);
        Assert.Contains(Roles.Admin, me.Roles);
        Assert.Contains("erp", me.Applications);
        Assert.Contains(Entitlements.ManageEntitlements, me.Entitlements);
    }

    [Fact]
    public async Task Refresh_RotatesCookieAndRejectsOldToken()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var loginResponse = await LoginRawAsync(
            client,
            TestOptions.AdminUserName,
            TestOptions.AdminPassword
        );
        loginResponse.EnsureSuccessStatusCode();

        var oldCookie = GetRefreshCookie(loginResponse);

        var refreshResponse = await client.PostAsync("/api/auth/refresh", null);
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);

        var newCookie = GetRefreshCookie(refreshResponse);
        Assert.NotEqual(oldCookie, newCookie);

        using var rawClient = CreateCookieLessClient(factory);
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        request.Headers.Add("Cookie", oldCookie);

        var reuseResponse = await rawClient.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);
    }

    [Fact]
    public async Task Logout_RevokesCurrentSession()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var loginResponse = await LoginRawAsync(
            client,
            TestOptions.AdminUserName,
            TestOptions.AdminPassword
        );
        loginResponse.EnsureSuccessStatusCode();

        var cookie = GetRefreshCookie(loginResponse);

        var logoutResponse = await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        using var rawClient = CreateCookieLessClient(factory);
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        request.Headers.Add("Cookie", cookie);

        var refreshResponse = await rawClient.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
    }

    [Fact]
    public async Task LogoutAll_RevokesEverySession()
    {
        using var factory = CreateFactory();
        using var clientA = CreateClient(factory);
        using var clientB = CreateClient(factory);

        var loginAResponse = await LoginRawAsync(
            clientA,
            TestOptions.AdminUserName,
            TestOptions.AdminPassword
        );
        loginAResponse.EnsureSuccessStatusCode();

        var loginA = await loginAResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(loginA);
        var cookieA = GetRefreshCookie(loginAResponse);

        var loginBResponse = await LoginRawAsync(
            clientB,
            TestOptions.AdminUserName,
            TestOptions.AdminPassword
        );
        loginBResponse.EnsureSuccessStatusCode();
        var cookieB = GetRefreshCookie(loginBResponse);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout-all");
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            loginA.AccessToken
        );

        var logoutResponse = await clientA.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        using var rawClient = CreateCookieLessClient(factory);

        foreach (var cookie in new[] { cookieA, cookieB })
        {
            var refreshRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
            refreshRequest.Headers.Add("Cookie", cookie);

            var refreshResponse = await rawClient.SendAsync(refreshRequest);
            Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
        }
    }

    [Fact]
    public async Task Viewer_CannotAccessAdminEndpoints()
    {
        using var factory = CreateFactory();
        using var viewerClient = CreateClient(factory);

        var viewerLogin = await LoginAsync(
            viewerClient,
            TestOptions.ViewerUserName,
            TestOptions.ViewerPassword
        );
        Authorize(viewerClient, viewerLogin.AccessToken);

        var forbidden = await viewerClient.GetAsync("/api/admin/entitlements");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        using var adminClient = CreateClient(factory);
        var adminLogin = await LoginAsync(
            adminClient,
            TestOptions.AdminUserName,
            TestOptions.AdminPassword
        );
        Authorize(adminClient, adminLogin.AccessToken);

        var allowed = await adminClient.GetAsync("/api/admin/entitlements");
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    [Fact]
    public async Task SessionExpiry_RejectsRefresh()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var loginResponse = await LoginRawAsync(
            client,
            TestOptions.AdminUserName,
            TestOptions.AdminPassword
        );
        loginResponse.EnsureSuccessStatusCode();
        var cookie = GetRefreshCookie(loginResponse);

        await using (var context = Fixture.CreateContext())
        {
            var session = await context.UserSessions.OrderByDescending(s => s.Id).FirstAsync();
            session.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1);
            await context.SaveChangesAsync();
        }

        using var rawClient = CreateCookieLessClient(factory);
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        request.Headers.Add("Cookie", cookie);

        var refreshResponse = await rawClient.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
    }

    [Fact]
    public async Task Refresh_WithoutCookie_ReturnsUnauthorized()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var response = await client.PostAsync("/api/auth/refresh", null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RevokedSession_RejectsAccessTokenImmediately()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var login = await LoginAsync(
            client,
            TestOptions.AdminUserName,
            TestOptions.AdminPassword
        );
        Authorize(client, login.AccessToken);

        // The token works while the session is active.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);

        await using (var context = Fixture.CreateContext())
        {
            var session = await context.UserSessions.SingleAsync();
            session.RevokedAtUtc = DateTime.UtcNow;
            session.RevocationReason = "Test revocation.";
            await context.SaveChangesAsync();
        }

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LogoutAll_RejectsExistingAccessToken()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var login = await LoginAsync(
            client,
            TestOptions.AdminUserName,
            TestOptions.AdminPassword
        );
        Authorize(client, login.AccessToken);

        var logoutResponse = await client.PostAsync("/api/auth/logout-all", null);
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
