using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Admin;

/// <summary>
/// Role and permission management. Create and retire custom roles, manage role members, and
/// grant or revoke entitlements on a role. Requires the <c>erp.admin.roles.manage</c>
/// entitlement.
/// </summary>
[ApiController]
[Route("api/admin/roles")]
[HasEntitlement(Entitlements.AdminRolesManage)]
public sealed class RolesController(IAuthorizationAdminService service) : ControllerBase
{
    /// <summary>
    /// Lists all roles with their user and entitlement counts.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RoleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> GetRoles(
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetRolesAsync(cancellationToken));
    }

    /// <summary>
    /// Returns a single role's details, including its concurrency stamp.
    /// </summary>
    /// <param name="roleId">The role id.</param>
    [HttpGet("{roleId:int}")]
    [ProducesResponseType<RoleDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleDetailDto>> GetRole(
        int roleId,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetRoleAsync(roleId, cancellationToken));
    }

    /// <summary>
    /// Creates a custom role. Built-in roles cannot be created or renamed.
    /// </summary>
    /// <param name="request">Role name and description.</param>
    [HttpPost]
    [ProducesResponseType<RoleDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoleDetailDto>> CreateRole(
        CreateRoleRequest request,
        CancellationToken cancellationToken
    )
    {
        var role = await service.CreateRoleAsync(request, cancellationToken);

        return Created($"/api/admin/roles/{role.Id}", role);
    }

    /// <summary>
    /// Updates a role's name and description. Built-in roles cannot be renamed.
    /// </summary>
    /// <param name="roleId">The role id.</param>
    /// <param name="request">The new name, description, and concurrency stamp.</param>
    [HttpPut("{roleId:int}")]
    [ProducesResponseType<RoleDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoleDetailDto>> UpdateRole(
        int roleId,
        UpdateRoleRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.UpdateRoleAsync(roleId, request, cancellationToken));
    }

    /// <summary>
    /// Retires a custom role. The role must have no remaining members, and built-in roles
    /// cannot be deleted.
    /// </summary>
    /// <param name="roleId">The role id.</param>
    [HttpDelete("{roleId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteRole(
        int roleId,
        CancellationToken cancellationToken
    )
    {
        await service.DeleteRoleAsync(roleId, cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Lists the users assigned to the role.
    /// </summary>
    /// <param name="roleId">The role id.</param>
    [HttpGet("{roleId:int}/members")]
    [ProducesResponseType<IReadOnlyList<RoleMemberDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<RoleMemberDto>>> GetRoleMembers(
        int roleId,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetRoleMembersAsync(roleId, cancellationToken));
    }

    /// <summary>
    /// Lists the entitlements granted to the role.
    /// </summary>
    /// <param name="roleId">The role id.</param>
    [HttpGet("{roleId:int}/entitlements")]
    [ProducesResponseType<RoleEntitlementsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleEntitlementsDto>> GetRoleEntitlements(
        int roleId,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetRoleEntitlementsAsync(roleId, cancellationToken));
    }

    /// <summary>
    /// Replaces the role's entitlements with the supplied set and revokes the sessions of
    /// every affected user.
    /// </summary>
    /// <param name="roleId">The role id.</param>
    /// <param name="request">The full set of entitlement ids to grant.</param>
    [HttpPut("{roleId:int}/entitlements")]
    [ProducesResponseType<RoleEntitlementsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleEntitlementsDto>> ReplaceRoleEntitlements(
        int roleId,
        UpdateRoleEntitlementsRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.ReplaceRoleEntitlementsAsync(roleId, request, cancellationToken));
    }

    /// <summary>
    /// Grants a single entitlement to the role and revokes the sessions of affected users.
    /// </summary>
    /// <param name="roleId">The role id.</param>
    /// <param name="entitlementId">The entitlement id.</param>
    [HttpPost("{roleId:int}/entitlements/{entitlementId:int}")]
    [ProducesResponseType<RoleEntitlementsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleEntitlementsDto>> AddRoleEntitlement(
        int roleId,
        int entitlementId,
        CancellationToken cancellationToken
    )
    {
        return Ok(
            await service.AddRoleEntitlementAsync(roleId, entitlementId, cancellationToken)
        );
    }

    /// <summary>
    /// Removes a single entitlement from the role and revokes the sessions of affected users.
    /// Administrative entitlements cannot be removed from the Admin role.
    /// </summary>
    /// <param name="roleId">The role id.</param>
    /// <param name="entitlementId">The entitlement id.</param>
    [HttpDelete("{roleId:int}/entitlements/{entitlementId:int}")]
    [ProducesResponseType<RoleEntitlementsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleEntitlementsDto>> RemoveRoleEntitlement(
        int roleId,
        int entitlementId,
        CancellationToken cancellationToken
    )
    {
        return Ok(
            await service.RemoveRoleEntitlementAsync(roleId, entitlementId, cancellationToken)
        );
    }
}
