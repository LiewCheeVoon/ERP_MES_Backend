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

        var session = new AppUserSession
        {
            UserId = user.Id,
            ExpiresAtUtc = now.AddMinutes(options.SessionLifetimeMinutes),
            LastSeenAtUtc = now,
            CreatedByIp = ipAddress,
        };

        context.UserSessions.Add(session);

        return await IssueTokensAsync(user, session, now, ipAddress, null, cancellationToken);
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

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var tokenHash = HashToken(refreshToken);

        var stored = await context
            .RefreshTokens.Include(t => t.Session)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (stored is null)
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }

        if (stored.RevokedAtUtc is not null)
        {
            // A revoked token is being reused. Assume theft and revoke every active session
            // for this user so the attacker loses access as well.
            await RevokeAllSessionsAsync(
                stored.UserId,
                "Refresh token reuse detected.",
                ipAddress,
                now,
                cancellationToken
            );
            await context.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Invalid refresh token.");
        }

        var session = stored.Session;

        if (session is null)
        {
            throw new UnauthorizedException("Session is no longer valid. Please log in again.");
        }

        if (session.RevokedAtUtc is not null)
        {
            throw new UnauthorizedException("Session has ended. Please log in again.");
        }

        if (session.ExpiresAtUtc <= now)
        {
            stored.RevokedAtUtc = now;
            stored.RevokedByIp = ipAddress;
            stored.RevocationReason = "Session expired.";

            session.RevokedAtUtc = now;
            session.RevokedByIp = ipAddress;
            session.RevocationReason = "Expired.";

            await context.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Session has expired. Please log in again.");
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

        stored.RevokedAtUtc = now;
        stored.RevokedByIp = ipAddress;
        stored.RevocationReason = "Rotated.";

        session.LastSeenAtUtc = now;

        return await IssueTokensAsync(user, session, now, ipAddress, stored, cancellationToken);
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
        var stored = await context
            .RefreshTokens.Include(t => t.Session)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (stored is null)
        {
            return;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (stored.RevokedAtUtc is null)
        {
            stored.RevokedAtUtc = now;
            stored.RevokedByIp = ipAddress;
            stored.RevocationReason = "Logout.";
        }

        if (stored.Session is { } session && session.RevokedAtUtc is null)
        {
            session.RevokedAtUtc = now;
            session.RevokedByIp = ipAddress;
            session.RevocationReason = "Logout.";
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task LogoutAllAsync(
        int userId,
        string? ipAddress,
        CancellationToken cancellationToken = default
    )
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        await RevokeAllSessionsAsync(
            userId,
            "Logout all devices.",
            ipAddress,
            now,
            cancellationToken
        );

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

        return await BuildUserDtoAsync(user, cancellationToken);
    }

    public Task<bool> IsSessionActiveAsync(
        int sessionId,
        int userId,
        CancellationToken cancellationToken = default
    )
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        return context.UserSessions.AnyAsync(
            session =>
                session.Id == sessionId
                && session.UserId == userId
                && session.RevokedAtUtc == null
                && session.ExpiresAtUtc > now,
            cancellationToken
        );
    }

    private async Task<AuthResult> IssueTokensAsync(
        AppUser user,
        AppUserSession session,
        DateTime now,
        string? ipAddress,
        RefreshToken? rotatedFrom,
        CancellationToken cancellationToken
    )
    {
        var options = authOptions.Value;

        var roles = await GetRolesAsync(user.Id, cancellationToken);
        var entitlements = await GetEntitlementsAsync(user.Id, cancellationToken);
        var applications = await GetApplicationsAsync(user.Id, cancellationToken);

        var refreshToken = GenerateRefreshToken();
        var refreshTokenHash = HashToken(refreshToken);

        var refreshExpiresAtUtc = now.AddDays(options.RefreshTokenDays);

        if (refreshExpiresAtUtc > session.ExpiresAtUtc)
        {
            refreshExpiresAtUtc = session.ExpiresAtUtc;
        }

        if (rotatedFrom is not null)
        {
            rotatedFrom.ReplacedByTokenHash = refreshTokenHash;
        }

        context.RefreshTokens.Add(
            new RefreshToken
            {
                UserId = user.Id,
                Session = session,
                TokenHash = refreshTokenHash,
                ExpiresAtUtc = refreshExpiresAtUtc,
                CreatedByIp = ipAddress,
            }
        );

        await context.SaveChangesAsync(cancellationToken);

        var accessToken = jwtTokenService.CreateAccessToken(
            user,
            session,
            roles,
            entitlements
        );

        var userDto = new AuthUserDto(
            user.Id,
            user.UserName,
            user.DisplayName,
            user.Email,
            applications,
            roles,
            entitlements
        );

        return new AuthResult(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            refreshToken,
            refreshExpiresAtUtc,
            session.ExpiresAtUtc,
            userDto
        );
    }

    private async Task<AuthUserDto> BuildUserDtoAsync(
        AppUser user,
        CancellationToken cancellationToken
    )
    {
        var roles = await GetRolesAsync(user.Id, cancellationToken);
        var entitlements = await GetEntitlementsAsync(user.Id, cancellationToken);
        var applications = await GetApplicationsAsync(user.Id, cancellationToken);

        return new AuthUserDto(
            user.Id,
            user.UserName,
            user.DisplayName,
            user.Email,
            applications,
            roles,
            entitlements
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

    private async Task<List<string>> GetApplicationsAsync(
        int userId,
        CancellationToken cancellationToken
    )
    {
        return await context
            .Users.Where(u => u.Id == userId)
            .SelectMany(u => u.UserRoles)
            .SelectMany(ur => ur.Role.RoleEntitlements)
            .Where(re => re.Entitlement.IsActive && re.Entitlement.ApplicationModule.IsActive)
            .Select(re => re.Entitlement.ApplicationModule.Code)
            .Distinct()
            .OrderBy(code => code)
            .ToListAsync(cancellationToken);
    }

    private async Task RevokeAllSessionsAsync(
        int userId,
        string reason,
        string? ipAddress,
        DateTime now,
        CancellationToken cancellationToken
    )
    {
        var sessions = await context
            .UserSessions.Where(s => s.UserId == userId && s.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions)
        {
            session.RevokedAtUtc = now;
            session.RevokedByIp = ipAddress;
            session.RevocationReason = reason;
        }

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
