using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ErpMes.API.Controllers.Admin;

[ApiController]
[Route("api/admin/entitlements")]
[HasEntitlement(Entitlements.AdminCatalogManage)]
[SwaggerTag(
    "Entitlement catalog. Entitlements are granular permissions such as "
        + "erp.mastercards.pricing.write. Codes are hierarchical, immutable after creation, and "
        + "enforced at the endpoint through [HasEntitlement]. Requires erp.admin.catalog.manage."
)]
public sealed class EntitlementsController(IAuthorizationAdminService service) : ControllerBase
{
    [HttpGet]
    [SwaggerOperation(
        Summary = "List entitlements",
        Description = "Lists entitlements, optionally scoped to one application."
    )]
    [ProducesResponseType<IReadOnlyList<EntitlementDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EntitlementDto>>> GetEntitlements(
        [FromQuery, SwaggerParameter("When set, returns only this application's entitlements.")]
            int? applicationModuleId,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetEntitlementsAsync(applicationModuleId, cancellationToken));
    }

    [HttpPost]
    [SwaggerOperation(
        Summary = "Create entitlement",
        Description = "Creates an entitlement under an application. The code must start with the "
            + "application code and a dot, for example erp.reports.read."
    )]
    [ProducesResponseType<EntitlementDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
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
    [SwaggerOperation(
        Summary = "Update entitlement",
        Description = "Updates an entitlement's name, description, and active state. The code is "
            + "immutable. Disabling an entitlement revokes the sessions of every affected user."
    )]
    [ProducesResponseType<EntitlementDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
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
    [SwaggerOperation(
        Summary = "Delete entitlement",
        Description = "Deletes an entitlement. Administrative entitlements cannot be deleted."
    )]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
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
