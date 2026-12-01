namespace ErpMes.Application.Authorization.Models;

public sealed record ApplicationDto(
    int Id,
    string Code,
    string Name,
    string? Description,
    bool IsActive
);

public sealed class CreateApplicationRequest
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}

public sealed class UpdateApplicationRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}
