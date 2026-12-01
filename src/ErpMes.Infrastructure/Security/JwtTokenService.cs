using System.Globalization;
using System.Text;
using ErpMes.Application.Auth;
using ErpMes.Application.Auth.Options;
using ErpMes.Domain.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ErpMes.Infrastructure.Security;

public sealed class JwtTokenService(
    IOptions<JwtOptions> jwtOptions,
    IOptions<AuthOptions> authOptions,
    TimeProvider timeProvider
) : IJwtTokenService
{
    public AccessToken CreateAccessToken(
        AppUser user,
        AppUserSession session,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> entitlements
    )
    {
        var jwt = jwtOptions.Value;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expiresAtUtc = now.AddMinutes(authOptions.Value.AccessTokenMinutes);

        // An access token must never outlive its session.
        if (expiresAtUtc > session.ExpiresAtUtc)
        {
            expiresAtUtc = session.ExpiresAtUtc;
        }

        // Array values become JSON arrays, which the JWT handler materializes as one claim
        // per entry when the token is validated.
        var claims = new Dictionary<string, object>
        {
            ["sub"] = user.Id.ToString(CultureInfo.InvariantCulture),
            ["sid"] = session.Id.ToString(CultureInfo.InvariantCulture),
            ["name"] = user.UserName,
            ["jti"] = Guid.NewGuid().ToString("N"),
            ["role"] = roles.ToArray(),
            ["entitlement"] = entitlements.ToArray(),
        };

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            claims["email"] = user.Email;
        }

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAtUtc,
            Claims = claims,
            SigningCredentials = CreateSigningCredentials(jwt.SigningKey),
        };

        var handler = new JsonWebTokenHandler();
        var token = handler.CreateToken(descriptor);

        return new AccessToken(token, expiresAtUtc);
    }

    private static SigningCredentials CreateSigningCredentials(string signingKey)
    {
        if (Encoding.UTF8.GetByteCount(signingKey) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey must be at least 32 bytes to sign HS256 tokens."
            );
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));

        return new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    }
}
