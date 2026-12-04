using System.Security.Claims;
using ErpMes.Application.Auth;
using ErpMes.Application.Auth.Models;
using ErpMes.Application.Auth.Options;
using ErpMes.Application.Common.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ErpMes.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IAuthService authService,
    IOptions<AuthOptions> authOptions
) : ControllerBase
{
    private AuthOptions Options => authOptions.Value;

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken
    )
    {
        var result = await authService.LoginAsync(
            request,
            GetIpAddress(),
            cancellationToken
        );

        SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresAtUtc);

        return Ok(ToResponse(result));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Refresh(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[Options.RefreshCookieName];

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new UnauthorizedException("Refresh token is missing.");
        }

        var result = await authService.RefreshAsync(
            refreshToken,
            GetIpAddress(),
            cancellationToken
        );

        SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresAtUtc);

        return Ok(ToResponse(result));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[Options.RefreshCookieName];

        await authService.LogoutAsync(refreshToken, GetIpAddress(), cancellationToken);

        Response.Cookies.Delete(
            Options.RefreshCookieName,
            CreateCookieOptions(DateTimeOffset.UtcNow.AddDays(-1))
        );

        return NoContent();
    }

    [HttpPost("logout-all")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();

        await authService.LogoutAllAsync(userId, GetIpAddress(), cancellationToken);

        Response.Cookies.Delete(
            Options.RefreshCookieName,
            CreateCookieOptions(DateTimeOffset.UtcNow.AddDays(-1))
        );

        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<AuthUserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthUserDto>> Me(CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        var user = await authService.GetUserAsync(userId, cancellationToken);

        if (user is null)
        {
            throw new UnauthorizedException("The account is no longer available.");
        }

        return Ok(user);
    }

    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken
    )
    {
        var userId = GetAuthenticatedUserId();
        var sessionId = GetSessionId();

        await authService.ChangePasswordAsync(userId, sessionId, request, cancellationToken);

        return NoContent();
    }

    private int? GetSessionId()
    {
        var sid = User.FindFirstValue("sid");

        return int.TryParse(sid, out var sessionId) ? sessionId : null;
    }

    private int GetAuthenticatedUserId()
    {
        var subject =
            User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(subject, out var userId))
        {
            throw new UnauthorizedException("Invalid access token.");
        }

        return userId;
    }

    private static LoginResponse ToResponse(AuthResult result) =>
        new(
            result.AccessToken,
            AsUtc(result.AccessTokenExpiresAtUtc),
            AsUtc(result.SessionExpiresAtUtc),
            result.User
        );

    private static DateTime AsUtc(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private void SetRefreshCookie(string token, DateTime expiresAtUtc)
    {
        var expires = new DateTimeOffset(DateTime.SpecifyKind(expiresAtUtc, DateTimeKind.Utc));
        Response.Cookies.Append(
            Options.RefreshCookieName,
            token,
            CreateCookieOptions(expires)
        );
    }

    private CookieOptions CreateCookieOptions(DateTimeOffset expiresAt) =>
        new()
        {
            HttpOnly = true,
            Secure = Options.RefreshCookieSecure,
            SameSite = ParseSameSite(Options.RefreshCookieSameSite),
            Path = Options.RefreshCookiePath,
            Expires = expiresAt,
            IsEssential = true,
        };

    private static SameSiteMode ParseSameSite(string? value) =>
        value?.Trim().ToLowerInvariant() switch
        {
            "none" => SameSiteMode.None,
            "strict" => SameSiteMode.Strict,
            _ => SameSiteMode.Lax,
        };

    private string? GetIpAddress() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
