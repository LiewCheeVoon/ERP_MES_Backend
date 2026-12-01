using Microsoft.AspNetCore.Authorization;

namespace ErpMes.API.Authorization;

public sealed class EntitlementAuthorizationHandler
    : AuthorizationHandler<EntitlementRequirement>
{
    public const string ClaimType = "entitlement";

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        EntitlementRequirement requirement
    )
    {
        if (context.User.HasClaim(ClaimType, requirement.Code))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
