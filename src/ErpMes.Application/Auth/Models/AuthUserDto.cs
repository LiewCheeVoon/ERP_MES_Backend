namespace ErpMes.Application.Auth.Models;

public sealed record AuthUserDto(
    int Id,
    string UserName,
    string DisplayName,
    string? Email,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Entitlements
);
