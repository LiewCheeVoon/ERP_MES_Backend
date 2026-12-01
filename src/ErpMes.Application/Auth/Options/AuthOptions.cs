namespace ErpMes.Application.Auth.Options;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;

    /// <summary>
    /// Absolute session lifetime. A user must log in again once this is reached, even if
    /// the refresh token is still being used.
    /// </summary>
    public int SessionLifetimeMinutes { get; set; } = 240;

    public int MaxFailedAccessAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;

    public string RefreshCookieName { get; set; } = "erpmes.refresh_token";
    public string RefreshCookiePath { get; set; } = "/api/auth";
    public bool RefreshCookieSecure { get; set; } = true;

    /// <summary>
    /// Lax, Strict, or None. Lax keeps the cookie usable for same-site development.
    /// </summary>
    public string RefreshCookieSameSite { get; set; } = "Lax";
}
