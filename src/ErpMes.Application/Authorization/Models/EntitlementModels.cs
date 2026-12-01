namespace ErpMes.Application.Authorization.Models;

public sealed record EntitlementDto(
    int Id,
    int ApplicationModuleId,
    string Code,
    string Name,
    string? Description,
    bool IsActive
);

public sealed class CreateEntitlementRequest
{
    public int ApplicationModuleId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}

public sealed class UpdateEntitlementRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}
