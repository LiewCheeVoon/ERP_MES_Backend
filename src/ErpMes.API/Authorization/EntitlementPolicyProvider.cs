using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace ErpMes.API.Authorization;

/// <summary>
/// Builds authorization policies from "Entitlement:{code}" names on demand, so adding a new
/// entitlement is a database row plus an attribute, not a startup registration.
/// </summary>
public sealed class EntitlementPolicyProvider : IAuthorizationPolicyProvider
{
    public const string PolicyPrefix = "Entitlement:";

    private readonly DefaultAuthorizationPolicyProvider _fallback;

    public EntitlementPolicyProvider(IOptions<AuthorizationOptions> options)
    {
        _fallback = new DefaultAuthorizationPolicyProvider(options);
    }

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() =>
        _fallback.GetDefaultPolicyAsync();

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() =>
        _fallback.GetFallbackPolicyAsync();

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!policyName.StartsWith(PolicyPrefix, StringComparison.Ordinal))
        {
            return _fallback.GetPolicyAsync(policyName);
        }

        var code = policyName[PolicyPrefix.Length..];

        if (string.IsNullOrWhiteSpace(code))
        {
            return Task.FromResult<AuthorizationPolicy?>(null);
        }

        var policy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new EntitlementRequirement(code))
            .Build();

        return Task.FromResult<AuthorizationPolicy?>(policy);
    }
}
