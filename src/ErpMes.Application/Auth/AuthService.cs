using System.Security.Cryptography;
using System.Text;
using ErpMes.Application.Auth.Models;
using ErpMes.Application.Auth.Options;
using ErpMes.Application.Common.Abstractions;
using ErpMes.Application.Common.Exceptions;
using ErpMes.Application.Common.Interfaces;
using ErpMes.Domain.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ErpMes.Application.Auth;

public sealed class AuthService(
    IErpMesDbContext context,
    IPasswordHasher passwordHasher,
    IJwtTokenService jwtTokenService,
    IOptions<AuthOptions> authOptions,
    TimeProvider timeProvider
) : IAuthService, IScopedService
{
    public async Task<AuthResult> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new UnauthorizedException("Invalid username or password.");
        }

        var options = authOptions.Value;
        var normalizedUserName = Normalize(request.UserName);

        var user = await context.Users.FirstOrDefaultAsync(
            u => u.NormalizedUserName == normalizedUserName,
            cancellationToken
        );

        if (user is null)
        {
            throw new UnauthorizedException("Invalid username or password.");
        }

        if (!user.IsActive)
        {
            throw new UnauthorizedException("The account is disabled.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (user.LockoutEndUtc is { } lockoutEnd && lockoutEnd > now)
        {
            throw new UnauthorizedException("The account is temporarily locked. Try again later.");
        }

        var verification = passwordHasher.VerifyPassword(
            user,
            user.PasswordHash,
            request.Password
        );

        if (verification == PasswordVerificationOutcome.Failed)
        {
            user.AccessFailedCount++;

            if (user.AccessFailedCount >= options.MaxFailedAccessAttempts)
            {
                user.LockoutEndUtc = now.AddMinutes(options.LockoutMinutes);
                user.AccessFailedCount = 0;
            }

            await context.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Invalid username or password.");
        }

        if (verification == PasswordVerificationOutcome.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        }

        user.AccessFailedCount = 0;
        user.LockoutEndUtc = null;
        user.LastLoginAtUtc = now;

        return await IssueTokensAsync(user, now, ipAddress, cancellationToken);
    }

    public async Task<AuthResult> RefreshAsync(
        string refreshToken,
        string? ipAddress,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new UnauthorizedException("Refresh token is missing.");
        }

        var options = authOptions.Value;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var tokenHash = HashToken(refreshToken);

        var stored = await context.RefreshTokens.FirstOrDefaultAsync(
            t => t.TokenHash == tokenHash,
            cancellationToken
        );

        if (stored is null)
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }

        if (stored.RevokedAtUtc is not null)
        {
            // A revoked token is being reused. Assume theft and revoke every active token
            // for this user so the attacker loses access as well.
            await RevokeActiveTokensAsync(
                stored.UserId,
                "Refresh token reuse detected.",
                ipAddress,
                now,
                cancellationToken
            );
            await context.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Invalid refresh token.");
        }

        if (stored.ExpiresAtUtc <= now)
        {
            stored.RevokedAtUtc = now;
            stored.RevokedByIp = ipAddress;
            stored.RevocationReason = "Expired.";
            await context.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Refresh token has expired.");
        }

        var user = await context.Users.FirstOrDefaultAsync(
            u => u.Id == stored.UserId,
            cancellationToken
        );

        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedException("The account is disabled.");
        }

        var newRefreshToken = GenerateRefreshToken();
        var newRefreshTokenHash = HashToken(newRefreshToken);
        var newRefreshExpiresAtUtc = now.AddDays(options.RefreshTokenDays);

        stored.RevokedAtUtc = now;
        stored.RevokedByIp = ipAddress;
        stored.RevocationReason = "Rotated.";
        stored.ReplacedByTokenHash = newRefreshTokenHash;

        context.RefreshTokens.Add(
            new RefreshToken
            {
                UserId = user.Id,
                TokenHash = newRefreshTokenHash,
                ExpiresAtUtc = newRefreshExpiresAtUtc,
                CreatedByIp = ipAddress,
            }
        );

        var roles = await GetRolesAsync(user.Id, cancellationToken);
        var entitlements = await GetEntitlementsAsync(user.Id, cancellationToken);
        var accessToken = jwtTokenService.CreateAccessToken(user, roles, entitlements);

        await context.SaveChangesAsync(cancellationToken);

        var userDto = new AuthUserDto(
            user.Id,
            user.UserName,
            user.DisplayName,
            user.Email,
            roles,
            entitlements
        );

        return new AuthResult(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            newRefreshToken,
            newRefreshExpiresAtUtc,
            userDto
        );
    }

    public async Task LogoutAsync(
        string? refreshToken,
        string? ipAddress,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var tokenHash = HashToken(refreshToken);
        var stored = await context.RefreshTokens.FirstOrDefaultAsync(
            t => t.TokenHash == tokenHash,
            cancellationToken
        );

        if (stored is null || stored.RevokedAtUtc is not null)
        {
            return;
        }

        stored.RevokedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        stored.RevokedByIp = ipAddress;
        stored.RevocationReason = "Logout.";

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<AuthUserDto?> GetUserAsync(
        int userId,
        CancellationToken cancellationToken = default
    )
    {
        var user = await context.Users.AsNoTracking().FirstOrDefaultAsync(
            u => u.Id == userId,
            cancellationToken
        );

        if (user is null || !user.IsActive)
        {
            return null;
        }

        var roles = await GetRolesAsync(user.Id, cancellationToken);
        var entitlements = await GetEntitlementsAsync(user.Id, cancellationToken);

        return new AuthUserDto(
            user.Id,
            user.UserName,
            user.DisplayName,
            user.Email,
            roles,
            entitlements
        );
    }

    private async Task<AuthResult> IssueTokensAsync(
        AppUser user,
        DateTime now,
        string? ipAddress,
        CancellationToken cancellationToken
    )
    {
        var options = authOptions.Value;
        var roles = await GetRolesAsync(user.Id, cancellationToken);
        var entitlements = await GetEntitlementsAsync(user.Id, cancellationToken);
        var accessToken = jwtTokenService.CreateAccessToken(user, roles, entitlements);

        var refreshToken = GenerateRefreshToken();
        var refreshTokenHash = HashToken(refreshToken);
        var refreshExpiresAtUtc = now.AddDays(options.RefreshTokenDays);

        context.RefreshTokens.Add(
            new RefreshToken
            {
                UserId = user.Id,
                TokenHash = refreshTokenHash,
                ExpiresAtUtc = refreshExpiresAtUtc,
                CreatedByIp = ipAddress,
            }
        );

        await context.SaveChangesAsync(cancellationToken);

        var userDto = new AuthUserDto(
            user.Id,
            user.UserName,
            user.DisplayName,
            user.Email,
            roles,
            entitlements
        );

        return new AuthResult(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            refreshToken,
            refreshExpiresAtUtc,
            userDto
        );
    }

    private async Task<List<string>> GetRolesAsync(
        int userId,
        CancellationToken cancellationToken
    )
    {
        return await context
            .Users.Where(u => u.Id == userId)
            .SelectMany(u => u.UserRoles)
            .Select(ur => ur.Role.Name)
            .Distinct()
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);
    }

    private async Task<List<string>> GetEntitlementsAsync(
        int userId,
        CancellationToken cancellationToken
    )
    {
        return await context
            .Users.Where(u => u.Id == userId)
            .SelectMany(u => u.UserRoles)
            .SelectMany(ur => ur.Role.RoleEntitlements)
            .Where(re => re.Entitlement.IsActive && re.Entitlement.ApplicationModule.IsActive)
            .Select(re => re.Entitlement.Code)
            .Distinct()
            .OrderBy(code => code)
            .ToListAsync(cancellationToken);
    }

    private async Task RevokeActiveTokensAsync(
        int userId,
        string reason,
        string? ipAddress,
        DateTime now,
        CancellationToken cancellationToken
    )
    {
        var tokens = await context
            .RefreshTokens.Where(t => t.UserId == userId && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.RevokedAtUtc = now;
            token.RevokedByIp = ipAddress;
            token.RevocationReason = reason;
        }
    }

    private static string Normalize(string value) => value.Trim().ToUpperInvariant();

    private static string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
