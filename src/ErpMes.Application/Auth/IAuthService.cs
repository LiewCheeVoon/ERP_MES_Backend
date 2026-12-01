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
}
