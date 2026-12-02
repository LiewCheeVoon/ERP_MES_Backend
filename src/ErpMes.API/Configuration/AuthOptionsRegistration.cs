using System.Text;
using ErpMes.Application.Auth.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ErpMes.API.Configuration;

public static class AuthOptionsRegistration
{
    private static readonly string[] AllowedSameSiteValues = ["Lax", "Strict", "None"];

    public static IServiceCollection AddAuthOptions(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services
            .AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Issuer), "Jwt:Issuer is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.Audience), "Jwt:Audience is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.SigningKey), "Jwt:SigningKey is required.")
            .Validate(
                o => Encoding.UTF8.GetByteCount(o.SigningKey) >= 32,
                "Jwt:SigningKey must be at least 32 bytes."
            )
            .Validate(
                o => o.ClockSkewSeconds >= 0,
                "Jwt:ClockSkewSeconds must be zero or greater."
            )
            .ValidateOnStart();

        services
            .AddOptions<AuthOptions>()
            .Bind(configuration.GetSection(AuthOptions.SectionName))
            .Validate(
                o => o.SessionLifetimeMinutes > 0,
                "Auth:SessionLifetimeMinutes must be greater than zero."
            )
            .Validate(
                o => o.AccessTokenMinutes > 0,
                "Auth:AccessTokenMinutes must be greater than zero."
            )
            .Validate(
                o => o.RefreshTokenDays > 0,
                "Auth:RefreshTokenDays must be greater than zero."
            )
            .Validate(
                o => o.MaxFailedAccessAttempts > 0,
                "Auth:MaxFailedAccessAttempts must be greater than zero."
            )
            .Validate(
                o => o.LockoutMinutes > 0,
                "Auth:LockoutMinutes must be greater than zero."
            )
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.RefreshCookieName),
                "Auth:RefreshCookieName is required."
            )
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.RefreshCookiePath)
                    && o.RefreshCookiePath.StartsWith('/'),
                "Auth:RefreshCookiePath must start with '/'."
            )
            .Validate(
                o => AllowedSameSiteValues.Contains(
                    o.RefreshCookieSameSite,
                    StringComparer.OrdinalIgnoreCase
                ),
                "Auth:RefreshCookieSameSite must be Lax, Strict, or None."
            )
            .Validate(
                o =>
                    !string.Equals(
                        o.RefreshCookieSameSite,
                        "None",
                        StringComparison.OrdinalIgnoreCase
                    ) || o.RefreshCookieSecure,
                "Auth:RefreshCookieSecure must be true when RefreshCookieSameSite is None."
            )
            .ValidateOnStart();

        services
            .AddOptions<SeedOptions>()
            .Bind(configuration.GetSection(SeedOptions.SectionName))
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.AdminUserName),
                "Seed:AdminUserName is required."
            )
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.AdminDisplayName),
                "Seed:AdminDisplayName is required."
            )
            .ValidateOnStart();

        return services;
    }
}
