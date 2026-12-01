using Microsoft.AspNetCore.Authorization;

namespace ErpMes.API.Authorization;

public sealed class EntitlementRequirement(string code) : IAuthorizationRequirement
{
    public string Code { get; } = code;
}
