using ErpMes.Application.Authorization.Models;

namespace ErpMes.Application.Authorization;

public interface IAuthorizationAdminService
{
    Task<IReadOnlyList<ApplicationDto>> GetApplicationsAsync(
        CancellationToken cancellationToken = default
    );

    Task<ApplicationDto> CreateApplicationAsync(
        CreateApplicationRequest request,
        CancellationToken cancellationToken = default
    );

    Task<ApplicationDto> UpdateApplicationAsync(
        int id,
        UpdateApplicationRequest request,
        CancellationToken cancellationToken = default
    );

    Task DeleteApplicationAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EntitlementDto>> GetEntitlementsAsync(
        int? applicationModuleId,
        CancellationToken cancellationToken = default
    );

    Task<EntitlementDto> CreateEntitlementAsync(
        CreateEntitlementRequest request,
        CancellationToken cancellationToken = default
    );

    Task<EntitlementDto> UpdateEntitlementAsync(
        int id,
        UpdateEntitlementRequest request,
        CancellationToken cancellationToken = default
    );

    Task DeleteEntitlementAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default);

    Task<RoleEntitlementsDto> GetRoleEntitlementsAsync(
        int roleId,
        CancellationToken cancellationToken = default
    );

    Task<RoleEntitlementsDto> ReplaceRoleEntitlementsAsync(
        int roleId,
        UpdateRoleEntitlementsRequest request,
        CancellationToken cancellationToken = default
    );

    Task<RoleEntitlementsDto> AddRoleEntitlementAsync(
        int roleId,
        int entitlementId,
        CancellationToken cancellationToken = default
    );

    Task<RoleEntitlementsDto> RemoveRoleEntitlementAsync(
        int roleId,
        int entitlementId,
        CancellationToken cancellationToken = default
    );
}
