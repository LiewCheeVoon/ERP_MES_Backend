using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ErpMes.API.Controllers.Admin;

[ApiController]
[Route("api/admin/applications")]
[HasEntitlement(Entitlements.AdminCatalogManage)]
[SwaggerTag(
    "Application catalog. Applications group entitlements under a module boundary (for example, "
        + "erp or mes). Requires erp.admin.catalog.manage."
)]
public sealed class ApplicationsController(IAuthorizationAdminService service) : ControllerBase
{
    [HttpGet]
    [SwaggerOperation(Summary = "List applications", Description = "Lists all applications.")]
    [ProducesResponseType<IReadOnlyList<ApplicationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApplicationDto>>> GetApplications(
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetApplicationsAsync(cancellationToken));
    }

    [HttpPost]
    [SwaggerOperation(
        Summary = "Create application",
        Description = "Creates an application. The code is lowercase, immutable, and unique."
    )]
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

    [HttpPut("{id:int}")]
    [SwaggerOperation(
        Summary = "Update application",
        Description = "Updates an application's name, description, and active state. Disabling an "
            + "application revokes the sessions of every affected user."
    )]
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

    [HttpDelete("{id:int}")]
    [SwaggerOperation(
        Summary = "Delete application",
        Description = "Deletes an application that has no entitlements."
    )]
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
