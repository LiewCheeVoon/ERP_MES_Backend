namespace ErpMes.Application.Auth.Models;

/// <summary>
/// JSON body returned by login and refresh. The refresh token is delivered separately in an
/// HttpOnly cookie and is never part of this payload.
/// </summary>
/// <param name="AccessToken">The short-lived JWT access token.</param>
/// <param name="AccessTokenExpiresAtUtc">When the access token expires.</param>
/// <param name="SessionExpiresAtUtc">The absolute end of the session, after which re-login is required.</param>
/// <param name="User">The authenticated user profile.</param>
public sealed record LoginResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    DateTime SessionExpiresAtUtc,
    AuthUserDto User
);
