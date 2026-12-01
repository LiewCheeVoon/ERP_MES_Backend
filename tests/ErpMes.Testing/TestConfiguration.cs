namespace ErpMes.Testing;

public static class TestConfiguration
{
    public static Dictionary<string, string?> ForApi(string connectionString) =>
        new()
        {
            ["ConnectionStrings:DefaultConnection"] = connectionString,
            ["Jwt:Issuer"] = TestOptions.Jwt().Issuer,
            ["Jwt:Audience"] = TestOptions.Jwt().Audience,
            ["Jwt:SigningKey"] = TestOptions.SigningKey,
            ["Jwt:ClockSkewSeconds"] = "0",
            ["Auth:AccessTokenMinutes"] = "15",
            ["Auth:RefreshTokenDays"] = "7",
            ["Auth:SessionLifetimeMinutes"] = "240",
            ["Auth:MaxFailedAccessAttempts"] = "5",
            ["Auth:LockoutMinutes"] = "15",
            ["Auth:RefreshCookieName"] = "erpmes.refresh_token",
            ["Auth:RefreshCookiePath"] = "/api/auth",
            ["Auth:RefreshCookieSecure"] = "false",
            ["Auth:RefreshCookieSameSite"] = "Lax",
            ["Seed:AdminUserName"] = TestOptions.AdminUserName,
            ["Seed:AdminEmail"] = "admin@erpmes.local",
            ["Seed:AdminDisplayName"] = "System Administrator",
            ["Seed:AdminPassword"] = TestOptions.AdminPassword,
        };
}
