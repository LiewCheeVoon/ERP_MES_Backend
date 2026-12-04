namespace ErpMes.Application.Authorization.Models;

/// <summary>A role assigned to a user.</summary>
public sealed record UserRoleDto(int Id, string Name, string? Description);

/// <summary>One row of the user list.</summary>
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

/// <summary>A user's profile, roles, and effective access.</summary>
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

/// <summary>One application in a user's effective access, with its entitlements.</summary>
public sealed record EffectiveApplicationDto(
    string ApplicationCode,
    string ApplicationName,
    IReadOnlyList<EffectiveEntitlementDto> Entitlements
);

/// <summary>One effective entitlement and the roles that grant it.</summary>
public sealed record EffectiveEntitlementDto(
    string Code,
    string Name,
    IReadOnlyList<string> GrantingRoles
);

/// <summary>Query parameters for listing users.</summary>
public sealed class UserListRequest
{
    /// <summary>Matches user name, display name, short name, or email.</summary>
    public string? Search { get; init; }

    /// <summary>When set, returns only active or only suspended users.</summary>
    public bool? IsActive { get; init; }

    /// <summary>When set, returns only users assigned to this role.</summary>
    public int? RoleId { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

/// <summary>Create-user request. The user must change the initial password on first login.</summary>
public sealed class CreateUserRequest
{
    /// <summary>The unique, immutable user name.</summary>
    public string UserName { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    /// <summary>Optional short alias (e.g. initials).</summary>
    public string? ShortName { get; init; }

    /// <summary>Optional contact number.</summary>
    public string? ContactNumber { get; init; }

    /// <summary>Optional email address; must be unique among non-deleted users.</summary>
    public string? Email { get; init; }

    /// <summary>The initial password (at least 8 characters).</summary>
    public string InitialPassword { get; init; } = string.Empty;

    /// <summary>The roles to assign.</summary>
    public IReadOnlyList<int> RoleIds { get; init; } = Array.Empty<int>();
}

/// <summary>Update-user profile request. The user name cannot be changed.</summary>
public sealed class UpdateUserRequest
{
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>Optional short alias; omit or send null to clear.</summary>
    public string? ShortName { get; init; }

    /// <summary>Optional contact number; omit or send null to clear.</summary>
    public string? ContactNumber { get; init; }

    /// <summary>Optional email address; omit or send null to clear.</summary>
    public string? Email { get; init; }

    /// <summary>Optional optimistic-concurrency stamp; a stale value is rejected with 409.</summary>
    public string? ConcurrencyStamp { get; init; }
}

/// <summary>Replace-user-roles request. The user's sessions are revoked after the change.</summary>
public sealed class UpdateUserRolesRequest
{
    /// <summary>The full set of role ids to assign.</summary>
    public IReadOnlyList<int> RoleIds { get; init; } = Array.Empty<int>();

    /// <summary>Optional optimistic-concurrency stamp.</summary>
    public string? ConcurrencyStamp { get; init; }

    /// <summary>Optional reason recorded in the audit trail.</summary>
    public string? Reason { get; init; }
}

/// <summary>Suspend or reactivate request.</summary>
public sealed class UpdateUserStatusRequest
{
    public bool IsActive { get; init; }

    /// <summary>Optional optimistic-concurrency stamp.</summary>
    public string? ConcurrencyStamp { get; init; }

    /// <summary>Optional reason recorded in the audit trail.</summary>
    public string? Reason { get; init; }
}
