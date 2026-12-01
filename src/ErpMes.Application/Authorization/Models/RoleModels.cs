namespace ErpMes.Application.Authorization.Models;

public sealed record RoleDto(
    int Id,
    string Name,
    string? Description,
    int UserCount,
    int EntitlementCount
);

public sealed record RoleEntitlementsDto(
    int RoleId,
    string RoleName,
    IReadOnlyList<EntitlementDto> Entitlements
);

public sealed class UpdateRoleEntitlementsRequest
{
    public IReadOnlyList<int> EntitlementIds { get; init; } = Array.Empty<int>();
}
