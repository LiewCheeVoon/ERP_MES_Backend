namespace ErpMes.Application.Authorization.Models;

public sealed record RoleDto(
    int Id,
    string Name,
    string? Description,
    int UserCount,
    int EntitlementCount
);

public sealed record RoleDetailDto(
    int Id,
    string Name,
    string? Description,
    int UserCount,
    int EntitlementCount,
    string ConcurrencyStamp
);

public sealed record RoleMemberDto(
    int Id,
    string UserName,
    string DisplayName,
    bool IsActive
);

public sealed class CreateRoleRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}

public sealed class UpdateRoleRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? ConcurrencyStamp { get; init; }
}

public sealed record RoleEntitlementsDto(
    int RoleId,
    string RoleName,
    IReadOnlyList<EntitlementDto> Entitlements
);

public sealed class UpdateRoleEntitlementsRequest
{
    public IReadOnlyList<int> EntitlementIds { get; init; } = Array.Empty<int>();
}
