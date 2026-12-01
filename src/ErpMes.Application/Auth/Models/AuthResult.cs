namespace ErpMes.Application.Auth.Models;

/// <summary>
/// Internal result of a successful login or refresh. The refresh token is returned to the
/// API layer so it can be written into an HttpOnly cookie and never exposed in JSON.
/// </summary>
public sealed record AuthResult(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    DateTime SessionExpiresAtUtc,
    AuthUserDto User
);
