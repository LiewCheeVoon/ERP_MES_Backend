namespace ErpMes.Application.Authorization.Models;

public sealed record UserRoleDto(int Id, string Name, string? Description);

public sealed record UserListItemDto(
    int Id,
    string UserName,
    string DisplayName,
    string? ShortName,
    string? Email,
    bool IsActive,
    bool MustChangePassword,
    DateTime? LastLoginAtUtc,
    IReadOnlyList<string> Roles
);

public sealed record UserDetailDto(
    int Id,
    string UserName,
    string DisplayName,
    string? ShortName,
    string? ContactNumber,
    string? Email,
    bool IsActive,
    bool MustChangePassword,
    DateTime? LastLoginAtUtc,
    string ConcurrencyStamp,
    IReadOnlyList<UserRoleDto> Roles,
    IReadOnlyList<EffectiveApplicationDto> EffectiveAccess
);

public sealed record EffectiveApplicationDto(
    string ApplicationCode,
    string ApplicationName,
    IReadOnlyList<EffectiveEntitlementDto> Entitlements
);

public sealed record EffectiveEntitlementDto(
    string Code,
    string Name,
    IReadOnlyList<string> GrantingRoles
);

public sealed class UserListRequest
{
    public string? Search { get; init; }
    public bool? IsActive { get; init; }
    public int? RoleId { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed class CreateUserRequest
{
    public string UserName { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string? ShortName { get; init; }
    public string? ContactNumber { get; init; }
    public string? Email { get; init; }
    public string InitialPassword { get; init; } = string.Empty;
    public IReadOnlyList<int> RoleIds { get; init; } = Array.Empty<int>();
}

public sealed class UpdateUserRequest
{
    public string DisplayName { get; init; } = string.Empty;
    public string? ShortName { get; init; }
    public string? ContactNumber { get; init; }
    public string? Email { get; init; }
    public string? ConcurrencyStamp { get; init; }
}

public sealed class UpdateUserRolesRequest
{
    public IReadOnlyList<int> RoleIds { get; init; } = Array.Empty<int>();
    public string? ConcurrencyStamp { get; init; }
    public string? Reason { get; init; }
}

public sealed class UpdateUserStatusRequest
{
    public bool IsActive { get; init; }
    public string? ConcurrencyStamp { get; init; }
    public string? Reason { get; init; }
}
