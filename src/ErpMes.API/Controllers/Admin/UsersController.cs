using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using ErpMes.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Admin;

[ApiController]
[Route("api/admin/users")]
[HasEntitlement(Entitlements.AdminUsersManage)]
public sealed class UsersController(IUserAdminService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<UserListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<UserListItemDto>>> GetUsers(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        [FromQuery] int? roleId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default
    )
    {
        return Ok(
            await service.GetUsersAsync(
                new UserListRequest
                {
                    Search = search,
                    IsActive = isActive,
                    RoleId = roleId,
                    Page = page,
                    PageSize = pageSize,
                },
                cancellationToken
            )
        );
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<UserDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDetailDto>> GetUser(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetUserAsync(id, cancellationToken));
    }

    [HttpGet("{id:int}/effective-access")]
    [ProducesResponseType<IReadOnlyList<EffectiveApplicationDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<EffectiveApplicationDto>>> GetEffectiveAccess(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetEffectiveAccessAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<UserDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDetailDto>> CreateUser(
        CreateUserRequest request,
        CancellationToken cancellationToken
    )
    {
        var user = await service.CreateUserAsync(request, cancellationToken);

        return Created($"/api/admin/users/{user.Id}", user);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<UserDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDetailDto>> UpdateUser(
        int id,
        UpdateUserRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.UpdateUserAsync(id, request, cancellationToken));
    }

    [HttpPut("{id:int}/roles")]
    [ProducesResponseType<UserDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDetailDto>> ReplaceUserRoles(
        int id,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.ReplaceUserRolesAsync(id, request, cancellationToken));
    }

    [HttpPut("{id:int}/status")]
    [ProducesResponseType<UserDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDetailDto>> SetUserStatus(
        int id,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.SetUserStatusAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:int}/revoke-sessions")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeSessions(
        int id,
        [FromQuery] string? reason,
        CancellationToken cancellationToken
    )
    {
        await service.RevokeUserSessionsAsync(id, reason, cancellationToken);

        return NoContent();
    }
}
