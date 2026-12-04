using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Admin;

/// <summary>
/// Application catalog. Applications group entitlements under a module boundary (e.g. <c>erp</c>
/// or <c>mes</c>). Requires the <c>erp.admin.catalog.manage</c> entitlement.
/// </summary>
[ApiController]
[Route("api/admin/applications")]
[HasEntitlement(Entitlements.AdminCatalogManage)]
public sealed class ApplicationsController(IAuthorizationAdminService service) : ControllerBase
{
    /// <summary>
    /// Lists all applications.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ApplicationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApplicationDto>>> GetApplications(
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetApplicationsAsync(cancellationToken));
    }

    /// <summary>
    /// Creates an application. The code is lowercase, immutable, and unique.
    /// </summary>
    /// <param name="request">The application code, name, and description.</param>
    [HttpPost]
    [ProducesResponseType<ApplicationDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApplicationDto>> CreateApplication(
        CreateApplicationRequest request,
        CancellationToken cancellationToken
    )
    {
        var application = await service.CreateApplicationAsync(request, cancellationToken);

        return Created($"/api/admin/applications/{application.Id}", application);
    }

    /// <summary>
    /// Updates an application's name, description, and active state. Disabling an application
    /// revokes the sessions of every affected user.
    /// </summary>
    /// <param name="id">The application id.</param>
    [HttpPut("{id:int}")]
    [ProducesResponseType<ApplicationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApplicationDto>> UpdateApplication(
        int id,
        UpdateApplicationRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.UpdateApplicationAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Deletes an application that has no entitlements.
    /// </summary>
    /// <param name="id">The application id.</param>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteApplication(
        int id,
        CancellationToken cancellationToken
    )
    {
        await service.DeleteApplicationAsync(id, cancellationToken);

        return NoContent();
    }
}
