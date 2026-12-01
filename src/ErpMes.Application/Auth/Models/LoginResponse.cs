namespace ErpMes.Application.Auth.Models;

/// <summary>
/// JSON body returned by login and refresh. The refresh token is delivered separately in an
/// HttpOnly cookie and is never part of this payload.
/// </summary>
public sealed record LoginResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    DateTime SessionExpiresAtUtc,
    AuthUserDto User
);
