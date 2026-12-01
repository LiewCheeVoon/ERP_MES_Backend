using ErpMes.Domain.Auth;

namespace ErpMes.Application.Auth;

public sealed record AccessToken(string Token, DateTime ExpiresAtUtc);

public interface IJwtTokenService
{
    AccessToken CreateAccessToken(
        AppUser user,
        AppUserSession session,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> entitlements
    );
}
