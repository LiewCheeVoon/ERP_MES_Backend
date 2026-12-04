using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using ErpMes.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Admin;

/// <summary>
/// User administration. Create, edit, suspend, and assign roles to users, and view each
/// user's effective access. Requires the <c>erp.admin.users.manage</c> entitlement.
/// </summary>
[ApiController]
[Route("api/admin/users")]
[HasEntitlement(Entitlements.AdminUsersManage)]
public sealed class UsersController(IUserAdminService service) : ControllerBase
{
    /// <summary>
    /// Lists users with paging, an optional text search, and optional status and role filters.
    /// </summary>
    /// <param name="search">Matches user name, display name, short name, or email.</param>
    /// <param name="isActive">When set, returns only active or only suspended users.</param>
    /// <param name="roleId">When set, returns only users assigned to this role.</param>
    /// <param name="page">One-based page number.</param>
    /// <param name="pageSize">Page size, capped at 100.</param>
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

    /// <summary>
    /// Returns one user's profile together with their assigned roles and effective access.
    /// </summary>
    /// <param name="id">The user id.</param>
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

    /// <summary>
    /// Returns the user's effective entitlements, grouped by application, with the roles that
    /// grant each entitlement.
    /// </summary>
    /// <param name="id">The user id.</param>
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

    /// <summary>
    /// Creates a user with an administrator-set initial password and optional roles. The user
    /// must change the password on first login (<c>mustChangePassword</c> is set to true).
    /// </summary>
    /// <param name="request">User name, display name, email, initial password, and roles.</param>
    [HttpPost]
    [ProducesResponseType<UserDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDetailDto>> CreateUser(
        CreateUserRequest request,
        CancellationToken cancellationToken
    )
    {
        var user = await service.CreateUserAsync(request, cancellationToken);

        return Created($"/api/admin/users/{user.Id}", user);
    }

    /// <summary>
    /// Updates a user's profile fields. The user name cannot be changed.
    /// </summary>
    /// <param name="id">The user id.</param>
    /// <param name="request">Display name, short name, contact number, and email.</param>
    [HttpPut("{id:int}")]
    [ProducesResponseType<UserDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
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

    /// <summary>
    /// Replaces the user's role assignments and revokes the user's active sessions so the new
    /// permissions take effect immediately.
    /// </summary>
    /// <param name="id">The user id.</param>
    /// <param name="request">The full set of role ids to assign.</param>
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

    /// <summary>
    /// Suspends or reactivates a user. Suspending revokes the user's sessions and rejects
    /// further logins.
    /// </summary>
    /// <param name="id">The user id.</param>
    /// <param name="request">The desired active state and an optional reason.</param>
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

    /// <summary>
    /// Revokes every active session and refresh token for the user.
    /// </summary>
    /// <param name="id">The user id.</param>
    /// <param name="reason">An optional reason recorded in the audit trail.</param>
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
