using Microsoft.AspNetCore.Authorization;

namespace ErpMes.API.Authorization;

[AttributeUsage(
    AttributeTargets.Class | AttributeTargets.Method,
    AllowMultiple = true,
    Inherited = true
)]
public sealed class HasEntitlementAttribute : AuthorizeAttribute
{
    public HasEntitlementAttribute(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("An entitlement code is required.", nameof(code));
        }

        Policy = EntitlementPolicyProvider.PolicyPrefix + code;
    }
}
