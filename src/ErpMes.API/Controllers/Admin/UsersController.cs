using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using ErpMes.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ErpMes.API.Controllers.Admin;

[ApiController]
[Route("api/admin/users")]
[HasEntitlement(Entitlements.AdminUsersManage)]
[SwaggerTag(
    "User administration. Create, edit, suspend, and assign roles to users, and view each user's "
        + "effective access. Requires erp.admin.users.manage."
)]
public sealed class UsersController(IUserAdminService service) : ControllerBase
{
    [HttpGet]
    [SwaggerOperation(
        Summary = "List users",
        Description = "Lists users with paging, an optional text search, and optional status and "
            + "role filters."
    )]
    [ProducesResponseType<PagedResult<UserListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<UserListItemDto>>> GetUsers(
        [FromQuery, SwaggerParameter("Matches user name, display name, short name, or email.")]
            string? search,
        [FromQuery, SwaggerParameter("When set, returns only active or only suspended users.")]
            bool? isActive,
        [FromQuery, SwaggerParameter("When set, returns only users assigned to this role.")]
            int? roleId,
        [FromQuery, SwaggerParameter("One-based page number.")] int page = 1,
        [FromQuery, SwaggerParameter("Page size, capped at 100.")] int pageSize = 20,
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
    [SwaggerOperation(
        Summary = "Get user",
        Description = "Returns one user's profile together with their assigned roles and effective "
            + "access."
    )]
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
    [SwaggerOperation(
        Summary = "Get effective access",
        Description = "Returns the user's effective entitlements, grouped by application, with the "
            + "roles that grant each entitlement."
    )]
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
    [SwaggerOperation(
        Summary = "Create user",
        Description = "Creates a user with an administrator-set initial password and optional "
            + "roles. The user must change the password on first login; mustChangePassword is set "
            + "to true."
    )]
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

    [HttpPut("{id:int}")]
    [SwaggerOperation(
        Summary = "Update user",
        Description = "Updates a user's profile fields. The user name cannot be changed."
    )]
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

    [HttpPut("{id:int}/roles")]
    [SwaggerOperation(
        Summary = "Replace user roles",
        Description = "Replaces the user's role assignments and revokes the user's active sessions "
            + "so the new permissions take effect immediately."
    )]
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
    [SwaggerOperation(
        Summary = "Suspend or reactivate user",
        Description = "Suspends or reactivates a user. Suspending revokes the user's sessions and "
            + "rejects further logins."
    )]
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
    [SwaggerOperation(
        Summary = "Revoke user sessions",
        Description = "Revokes every active session and refresh token for the user."
    )]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeSessions(
        int id,
        [FromQuery, SwaggerParameter("An optional reason recorded in the audit trail.")]
            string? reason,
        CancellationToken cancellationToken
    )
    {
        await service.RevokeUserSessionsAsync(id, reason, cancellationToken);

        return NoContent();
    }
}
