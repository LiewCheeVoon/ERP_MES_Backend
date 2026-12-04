using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Admin;

[ApiController]
[Route("api/admin/applications")]
[HasEntitlement(Entitlements.AdminCatalogManage)]
public sealed class ApplicationsController(IAuthorizationAdminService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ApplicationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApplicationDto>>> GetApplications(
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetApplicationsAsync(cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<ApplicationDto>(StatusCodes.Status201Created)]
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
    [ProducesResponseType<ApplicationDto>(StatusCodes.Status200OK)]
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
