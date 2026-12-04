using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Admin;

[ApiController]
[Route("api/admin/roles")]
[HasEntitlement(Entitlements.AdminRolesManage)]
public sealed class RolesController(IAuthorizationAdminService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RoleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> GetRoles(
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetRolesAsync(cancellationToken));
    }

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

    [HttpPost]
    [ProducesResponseType<RoleDetailDto>(StatusCodes.Status201Created)]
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
    [ProducesResponseType<RoleDetailDto>(StatusCodes.Status200OK)]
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
    [ProducesResponseType<RoleEntitlementsDto>(StatusCodes.Status200OK)]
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
    [ProducesResponseType<RoleEntitlementsDto>(StatusCodes.Status200OK)]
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
