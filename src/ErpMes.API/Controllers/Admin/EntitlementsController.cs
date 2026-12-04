using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Admin;

[ApiController]
[Route("api/admin/entitlements")]
[HasEntitlement(Entitlements.AdminCatalogManage)]
public sealed class EntitlementsController(IAuthorizationAdminService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<EntitlementDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EntitlementDto>>> GetEntitlements(
        [FromQuery] int? applicationModuleId,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetEntitlementsAsync(applicationModuleId, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<EntitlementDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EntitlementDto>> CreateEntitlement(
        CreateEntitlementRequest request,
        CancellationToken cancellationToken
    )
    {
        var entitlement = await service.CreateEntitlementAsync(request, cancellationToken);

        return Created($"/api/admin/entitlements/{entitlement.Id}", entitlement);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<EntitlementDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EntitlementDto>> UpdateEntitlement(
        int id,
        UpdateEntitlementRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.UpdateEntitlementAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteEntitlement(
        int id,
        CancellationToken cancellationToken
    )
    {
        await service.DeleteEntitlementAsync(id, cancellationToken);

        return NoContent();
    }
}
