using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using ErpMes.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Admin;

/// <summary>
/// Access audit trail. Read the append-only history of access-control changes (users, roles,
/// entitlements, and applications). Requires the <c>erp.admin.audit.read</c> entitlement.
/// </summary>
[ApiController]
[Route("api/admin/audit")]
[HasEntitlement(Entitlements.AdminAuditRead)]
public sealed class AuditController(IAuthorizationAdminService service) : ControllerBase
{
    /// <summary>
    /// Lists audit entries newest-first with paging and optional filters.
    /// </summary>
    /// <param name="search">Matches the actor name, target key, or action.</param>
    /// <param name="action">Filters to an exact action, e.g. <c>user.created</c>.</param>
    /// <param name="targetType">
    /// Filters to a target type: <c>User</c>, <c>Role</c>, <c>Application</c>, or
    /// <c>Entitlement</c>.
    /// </param>
    /// <param name="page">One-based page number.</param>
    /// <param name="pageSize">Page size, capped at 100.</param>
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
