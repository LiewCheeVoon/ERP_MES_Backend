using ErpMes.Application.Authorization.Models;
using ErpMes.Application.Common.Models;

namespace ErpMes.Application.Authorization;

public interface IUserAdminService
{
    Task<PagedResult<UserListItemDto>> GetUsersAsync(
        UserListRequest request,
        CancellationToken cancellationToken = default
    );

    Task<UserDetailDto> GetUserAsync(int userId, CancellationToken cancellationToken = default);

    Task<UserDetailDto> CreateUserAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken = default
    );

    Task<UserDetailDto> UpdateUserAsync(
        int userId,
        UpdateUserRequest request,
        CancellationToken cancellationToken = default
    );

    Task<UserDetailDto> ReplaceUserRolesAsync(
        int userId,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken = default
    );

    Task<UserDetailDto> SetUserStatusAsync(
        int userId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken = default
    );

    Task RevokeUserSessionsAsync(
        int userId,
        string? reason,
        CancellationToken cancellationToken = default
    );

    Task<IReadOnlyList<EffectiveApplicationDto>> GetEffectiveAccessAsync(
        int userId,
        CancellationToken cancellationToken = default
    );
}
