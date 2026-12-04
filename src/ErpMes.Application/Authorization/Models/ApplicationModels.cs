namespace ErpMes.Application.Authorization.Models;

/// <summary>An application in the catalog.</summary>
public sealed record ApplicationDto(
    int Id,
    string Code,
    string Name,
    string? Description,
    bool IsActive
);

/// <summary>Create-application request. The code is lowercase, immutable, and unique.</summary>
public sealed class CreateApplicationRequest
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}

/// <summary>Update-application request. The code cannot be changed.</summary>
public sealed class UpdateApplicationRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}
