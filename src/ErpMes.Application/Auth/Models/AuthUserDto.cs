namespace ErpMes.Application.Auth.Models;

public sealed record AuthUserDto(
    int Id,
    string UserName,
    string DisplayName,
    string? Email,
    IReadOnlyList<string> Applications,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Entitlements,
    bool MustChangePassword
);
