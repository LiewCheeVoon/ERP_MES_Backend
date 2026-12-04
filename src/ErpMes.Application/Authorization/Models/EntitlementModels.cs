namespace ErpMes.Application.Authorization.Models;

/// <summary>An entitlement in the catalog.</summary>
public sealed record EntitlementDto(
    int Id,
    int ApplicationModuleId,
    string Code,
    string Name,
    string? Description,
    bool IsActive
);

/// <summary>Create-entitlement request. The code is immutable after creation.</summary>
public sealed class CreateEntitlementRequest
{
    /// <summary>The parent application id.</summary>
    public int ApplicationModuleId { get; init; }

    /// <summary>The hierarchical code, e.g. <c>erp.reports.read</c>.</summary>
    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}

/// <summary>Update-entitlement request. The code cannot be changed.</summary>
public sealed class UpdateEntitlementRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}
