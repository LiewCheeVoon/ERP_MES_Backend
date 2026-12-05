using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ErpMes.API.Controllers.Admin;

[ApiController]
[Route("api/admin/roles")]
[HasEntitlement(Entitlements.AdminRolesManage)]
[SwaggerTag(
    "Role and permission management. Create and retire custom roles, manage role members, and "
        + "grant or revoke entitlements on a role. Requires erp.admin.roles.manage."
)]
public sealed class RolesController(IAuthorizationAdminService service) : ControllerBase
{
    [HttpGet]
    [SwaggerOperation(
        Summary = "List roles",
        Description = "Lists all roles with their user and entitlement counts."
    )]
    [ProducesResponseType<IReadOnlyList<RoleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> GetRoles(
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetRolesAsync(cancellationToken));
    }

    [HttpGet("{roleId:int}")]
    [SwaggerOperation(
        Summary = "Get role",
        Description = "Returns a single role's details, including its concurrency stamp."
    )]
    [ProducesResponseType<RoleDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleDetailDto>> GetRole(
        int roleId,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetRoleAsync(roleId, cancellationToken));
    }

    [HttpPost]
    [SwaggerOperation(
        Summary = "Create role",
        Description = "Creates a custom role. Built-in roles cannot be created or renamed."
    )]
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

    [HttpPut("{roleId:int}")]
    [SwaggerOperation(
        Summary = "Update role",
        Description = "Updates a role's name and description. Built-in roles cannot be renamed."
    )]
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

    [HttpDelete("{roleId:int}")]
    [SwaggerOperation(
        Summary = "Delete role",
        Description = "Retires a custom role. The role must have no remaining members, and "
            + "built-in roles cannot be deleted."
    )]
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

    [HttpGet("{roleId:int}/members")]
    [SwaggerOperation(
        Summary = "List role members",
        Description = "Lists the users assigned to the role."
    )]
    [ProducesResponseType<IReadOnlyList<RoleMemberDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<RoleMemberDto>>> GetRoleMembers(
        int roleId,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetRoleMembersAsync(roleId, cancellationToken));
    }

    [HttpGet("{roleId:int}/entitlements")]
    [SwaggerOperation(
        Summary = "Get role entitlements",
        Description = "Lists the entitlements granted to the role."
    )]
    [ProducesResponseType<RoleEntitlementsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleEntitlementsDto>> GetRoleEntitlements(
        int roleId,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetRoleEntitlementsAsync(roleId, cancellationToken));
    }

    [HttpPut("{roleId:int}/entitlements")]
    [SwaggerOperation(
        Summary = "Replace role entitlements",
        Description = "Replaces the role's entitlements with the supplied set and revokes the "
            + "sessions of every affected user."
    )]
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

    [HttpPost("{roleId:int}/entitlements/{entitlementId:int}")]
    [SwaggerOperation(
        Summary = "Grant entitlement",
        Description = "Grants a single entitlement to the role and revokes the sessions of "
            + "affected users."
    )]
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

    [HttpDelete("{roleId:int}/entitlements/{entitlementId:int}")]
    [SwaggerOperation(
        Summary = "Revoke entitlement",
        Description = "Removes a single entitlement from the role and revokes the sessions of "
            + "affected users. Administrative entitlements cannot be removed from the Admin role."
    )]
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
