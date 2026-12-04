using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Admin;

/// <summary>
/// Entitlement catalog. Entitlements are granular permissions such as
/// <c>erp.mastercards.pricing.write</c>. Codes are hierarchical, immutable after creation, and
/// enforced at the endpoint through <c>[HasEntitlement]</c>. Requires the
/// <c>erp.admin.catalog.manage</c> entitlement.
/// </summary>
[ApiController]
[Route("api/admin/entitlements")]
[HasEntitlement(Entitlements.AdminCatalogManage)]
public sealed class EntitlementsController(IAuthorizationAdminService service) : ControllerBase
{
    /// <summary>
    /// Lists entitlements, optionally scoped to one application.
    /// </summary>
    /// <param name="applicationModuleId">When set, returns only this application's entitlements.</param>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<EntitlementDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EntitlementDto>>> GetEntitlements(
        [FromQuery] int? applicationModuleId,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetEntitlementsAsync(applicationModuleId, cancellationToken));
    }

    /// <summary>
    /// Creates an entitlement under an application. The code must start with the application
    /// code and a dot, e.g. <c>erp.reports.read</c>.
    /// </summary>
    /// <param name="request">The application id, code, name, and description.</param>
    [HttpPost]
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

    /// <summary>
    /// Updates an entitlement's name, description, and active state. The code is immutable.
    /// Disabling an entitlement revokes the sessions of every affected user.
    /// </summary>
    /// <param name="id">The entitlement id.</param>
    [HttpPut("{id:int}")]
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

    /// <summary>
    /// Deletes an entitlement. Administrative entitlements cannot be deleted.
    /// </summary>
    /// <param name="id">The entitlement id.</param>
    [HttpDelete("{id:int}")]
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
