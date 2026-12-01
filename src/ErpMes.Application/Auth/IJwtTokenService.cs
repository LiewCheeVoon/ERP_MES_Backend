using ErpMes.Domain.Auth;

namespace ErpMes.Application.Auth;

public sealed record AccessToken(string Token, DateTime ExpiresAtUtc);

public interface IJwtTokenService
{
    AccessToken CreateAccessToken(
        AppUser user,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> entitlements
    );
}
