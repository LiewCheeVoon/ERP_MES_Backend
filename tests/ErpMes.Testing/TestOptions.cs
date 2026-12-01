using ErpMes.Application.Auth.Options;

namespace ErpMes.Testing;

public static class TestOptions
{
    public static readonly string SigningKey = new('k', 64);

    public const string AdminUserName = "admin";
    public const string AdminPassword = "Test!Password#1";

    public const string ViewerUserName = "viewer";
    public const string ViewerPassword = "Test!Password#2";

    public static JwtOptions Jwt() =>
        new()
        {
            Issuer = "ErpMes.API",
            Audience = "ErpMes.Client",
            SigningKey = SigningKey,
            ClockSkewSeconds = 0,
        };

    public static AuthOptions Auth() =>
        new()
        {
            AccessTokenMinutes = 15,
            RefreshTokenDays = 7,
            SessionLifetimeMinutes = 240,
            MaxFailedAccessAttempts = 5,
            LockoutMinutes = 15,
            RefreshCookieName = "erpmes.refresh_token",
            RefreshCookiePath = "/api/auth",
            RefreshCookieSecure = false,
            RefreshCookieSameSite = "Lax",
        };

    public static SeedOptions Seed() =>
        new()
        {
            AdminUserName = AdminUserName,
            AdminEmail = "admin@erpmes.local",
            AdminDisplayName = "System Administrator",
            AdminPassword = AdminPassword,
        };
}
