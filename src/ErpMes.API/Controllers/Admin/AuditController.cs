using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using ErpMes.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ErpMes.API.Controllers.Admin;

[ApiController]
[Route("api/admin/audit")]
[HasEntitlement(Entitlements.AdminAuditRead)]
[SwaggerTag(
    "Access audit trail. Read the append-only history of access-control changes (users, roles, "
        + "entitlements, and applications). Requires erp.admin.audit.read."
)]
public sealed class AuditController(IAuthorizationAdminService service) : ControllerBase
{
    [HttpGet]
    [SwaggerOperation(
        Summary = "List audit entries",
        Description = "Lists audit entries newest-first with paging and optional filters. search "
            + "matches the actor name, target key, or action; action filters to an exact action "
            + "(for example user.created); targetType filters to User, Role, Application, or "
            + "Entitlement."
    )]
    [ProducesResponseType<PagedResult<AuditEntryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AuditEntryDto>>> GetAuditEntries(
        [FromQuery, SwaggerParameter("Matches the actor name, target key, or action.")]
            string? search,
        [FromQuery, SwaggerParameter("Filters to an exact action, for example user.created.")]
            string? action,
        [FromQuery, SwaggerParameter("Filters to User, Role, Application, or Entitlement.")]
            string? targetType,
        [FromQuery, SwaggerParameter("One-based page number.")] int page = 1,
        [FromQuery, SwaggerParameter("Page size, capped at 100.")] int pageSize = 20,
        CancellationToken cancellationToken = default
    )
    {
        return Ok(
            await service.GetAuditEntriesAsync(
                new AuditListRequest
                {
                    Search = search,
                    Action = action,
                    TargetType = targetType,
                    Page = page,
                    PageSize = pageSize,
                },
                cancellationToken
            )
        );
    }
}
