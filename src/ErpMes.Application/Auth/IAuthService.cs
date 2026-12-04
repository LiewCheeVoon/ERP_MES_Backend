using ErpMes.Application.Auth.Models;

namespace ErpMes.Application.Auth;

public interface IAuthService
{
    Task<AuthResult> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default
    );

    Task<AuthResult> RefreshAsync(
        string refreshToken,
        string? ipAddress,
        CancellationToken cancellationToken = default
    );

    Task LogoutAsync(
        string? refreshToken,
        string? ipAddress,
        CancellationToken cancellationToken = default
    );

    Task LogoutAllAsync(
        int userId,
        string? ipAddress,
        CancellationToken cancellationToken = default
    );

    Task<AuthUserDto?> GetUserAsync(int userId, CancellationToken cancellationToken = default);

    Task ChangePasswordAsync(
        int userId,
        int? currentSessionId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Returns true when the session still exists, belongs to the user, and has not been
    /// revoked or expired. Used to enforce revocation on access tokens that are still within
    /// their own lifetime window.
    /// </summary>
    Task<bool> IsSessionActiveAsync(
        int sessionId,
        int userId,
        CancellationToken cancellationToken = default
    );
}
