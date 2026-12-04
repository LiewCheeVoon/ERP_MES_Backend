using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using ErpMes.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Admin;

[ApiController]
[Route("api/admin/audit")]
[HasEntitlement(Entitlements.AdminAuditRead)]
public sealed class AuditController(IAuthorizationAdminService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<AuditEntryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AuditEntryDto>>> GetAuditEntries(
        [FromQuery] string? search,
        [FromQuery] string? action,
        [FromQuery] string? targetType,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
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
