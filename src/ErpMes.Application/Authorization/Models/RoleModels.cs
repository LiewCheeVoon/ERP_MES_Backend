namespace ErpMes.Application.Authorization.Models;

/// <summary>One row of the role list.</summary>
public sealed record RoleDto(
    int Id,
    string Name,
    string? Description,
    int UserCount,
    int EntitlementCount
);

/// <summary>A role's details, including its concurrency stamp.</summary>
public sealed record RoleDetailDto(
    int Id,
    string Name,
    string? Description,
    int UserCount,
    int EntitlementCount,
    string ConcurrencyStamp
);

/// <summary>A user assigned to a role.</summary>
public sealed record RoleMemberDto(
    int Id,
    string UserName,
    string DisplayName,
    bool IsActive
);

/// <summary>Create-role request.</summary>
public sealed class CreateRoleRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}

/// <summary>Update-role request. Built-in roles cannot be renamed.</summary>
public sealed class UpdateRoleRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }

    /// <summary>Optional optimistic-concurrency stamp; a stale value is rejected with 409.</summary>
    public string? ConcurrencyStamp { get; init; }
}

/// <summary>A role and its granted entitlements.</summary>
public sealed record RoleEntitlementsDto(
    int RoleId,
    string RoleName,
    IReadOnlyList<EntitlementDto> Entitlements
);

/// <summary>Replace-role-entitlements request. Affected users' sessions are revoked.</summary>
public sealed class UpdateRoleEntitlementsRequest
{
    /// <summary>The full set of entitlement ids to grant.</summary>
    public IReadOnlyList<int> EntitlementIds { get; init; } = Array.Empty<int>();
}
