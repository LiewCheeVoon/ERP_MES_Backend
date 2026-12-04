namespace ErpMes.Application.Auth.Models;

/// <summary>
/// The authenticated user, returned by login, refresh, and <c>GET /api/auth/me</c>.
/// </summary>
/// <param name="Id">The user id.</param>
/// <param name="UserName">The unique user name.</param>
/// <param name="DisplayName">The display name.</param>
/// <param name="Email">The email address, when set.</param>
/// <param name="Applications">The application codes the user can access.</param>
/// <param name="Roles">The role names assigned to the user.</param>
/// <param name="Entitlements">The effective entitlement codes across the user's roles.</param>
/// <param name="MustChangePassword">
/// When true, the user must change their password before normal use.
/// </param>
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
