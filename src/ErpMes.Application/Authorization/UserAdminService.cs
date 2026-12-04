using ErpMes.Application.Auth;
using ErpMes.Application.Authorization.Models;
using ErpMes.Application.Common.Abstractions;
using ErpMes.Application.Common.Exceptions;
using ErpMes.Application.Common.Interfaces;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Common.Validation;
using ErpMes.Domain.Auth;
using Microsoft.EntityFrameworkCore;

namespace ErpMes.Application.Authorization;

public sealed class UserAdminService(
    IErpMesDbContext context,
    IPasswordHasher passwordHasher,
    ICurrentUserService currentUserService,
    TimeProvider timeProvider
) : IUserAdminService, IScopedService
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;
    private const int MinPasswordLength = 8;

    private static readonly string AdminRoleName = Roles.Admin.ToUpperInvariant();

    public async Task<PagedResult<UserListItemDto>> GetUsersAsync(
        UserListRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var page = Math.Max(1, request.Page);
        var pageSize =
            request.PageSize <= 0 ? DefaultPageSize : Math.Min(request.PageSize, MaxPageSize);

        var query = context.Users.AsNoTracking();

        if (request.IsActive is { } isActive)
        {
            query = query.Where(user => user.IsActive == isActive);
        }

        if (request.RoleId is { } roleId)
        {
            query = query.Where(user => user.UserRoles.Any(ur => ur.RoleId == roleId));
        }

        var search = request.Search?.Trim();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(user =>
                user.UserName.Contains(search)
                || user.DisplayName.Contains(search)
                || (user.ShortName != null && user.ShortName.Contains(search))
                || (user.Email != null && user.Email.Contains(search))
            );
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new
            {
                user.Id,
                user.UserName,
                user.DisplayName,
                user.ShortName,
                user.Email,
                user.IsActive,
                user.MustChangePassword,
                user.LastLoginAtUtc,
                Roles = user.UserRoles.Select(ur => ur.Role.Name).OrderBy(name => name).ToList(),
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(row => new UserListItemDto(
                row.Id,
                row.UserName,
                row.DisplayName,
                row.ShortName,
                row.Email,
                row.IsActive,
                row.MustChangePassword,
                row.LastLoginAtUtc,
                row.Roles
            ))
            .ToList();

        return new PagedResult<UserListItemDto>(items, page, pageSize, totalCount);
    }

    public async Task<UserDetailDto> GetUserAsync(
        int userId,
        CancellationToken cancellationToken = default
    )
    {
        if (!await context.Users.AnyAsync(user => user.Id == userId, cancellationToken))
        {
            throw new NotFoundException($"User {userId} was not found.");
        }

        return await BuildDetailAsync(userId, cancellationToken);
    }

    public async Task<UserDetailDto> CreateUserAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var userName = NormalizeUserName(request.UserName);
        var displayName = InputValidation.RequireText(request.DisplayName, "Display name", 200);
        var email = InputValidation.OptionalEmail(request.Email, "Email address");
        var normalizedEmail = email?.ToUpperInvariant();

        if (await context.Users.AnyAsync(u => u.NormalizedUserName == userName, cancellationToken))
        {
            throw new ConflictException($"User name '{request.UserName.Trim()}' already exists.");
        }

        if (
            normalizedEmail is not null
            && await context.Users.AnyAsync(
                u => u.NormalizedEmail == normalizedEmail,
                cancellationToken
            )
        )
        {
            throw new ConflictException($"Email address '{email}' is already in use.");
        }

        var password = RequireInitialPassword(request.InitialPassword);

        var roleIds = request.RoleIds.Distinct().ToList();
        await EnsureRolesExistAsync(roleIds, cancellationToken);

        var user = new AppUser
        {
            UserName = request.UserName.Trim(),
            NormalizedUserName = userName,
            DisplayName = displayName,
            ShortName = InputValidation.OptionalText(request.ShortName, "Short name", 100),
            ContactNumber = InputValidation.OptionalText(
                request.ContactNumber,
                "Contact number",
                50
            ),
            Email = email,
            NormalizedEmail = normalizedEmail,
            SecurityStamp = Guid.NewGuid().ToString("N"),
            ConcurrencyStamp = Guid.NewGuid().ToString("N"),
            MustChangePassword = true,
            IsActive = true,
        };

        user.PasswordHash = passwordHasher.HashPassword(user, password);

        foreach (var roleId in roleIds)
        {
            user.UserRoles.Add(new AppUserRole { RoleId = roleId });
        }

        context.Users.Add(user);

        AccessAudit.Record(
            context,
            "user.created",
            "User",
            user.UserName,
            currentUserService,
            timeProvider,
            details: new { roleIds.Count }
        );

        await context.SaveChangesAsync(cancellationToken);

        return await BuildDetailAsync(user.Id, cancellationToken);
    }

    public async Task<UserDetailDto> UpdateUserAsync(
        int userId,
        UpdateUserRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var user =
            await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException($"User {userId} was not found.");

        EnforceConcurrency(user, request.ConcurrencyStamp);

        var email = InputValidation.OptionalEmail(request.Email, "Email address");
        var normalizedEmail = email?.ToUpperInvariant();

        if (
            normalizedEmail is not null
            && await context.Users.AnyAsync(
                u => u.NormalizedEmail == normalizedEmail && u.Id != userId,
                cancellationToken
            )
        )
        {
            throw new ConflictException($"Email address '{email}' is already in use.");
        }

        user.DisplayName = InputValidation.RequireText(
            request.DisplayName,
            "Display name",
            200
        );
        user.ShortName = InputValidation.OptionalText(request.ShortName, "Short name", 100);
        user.ContactNumber = InputValidation.OptionalText(
            request.ContactNumber,
            "Contact number",
            50
        );
        user.Email = email;
        user.NormalizedEmail = normalizedEmail;
        user.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        AccessAudit.Record(
            context,
            "user.updated",
            "User",
            user.UserName,
            currentUserService,
            timeProvider
        );

        await context.SaveChangesAsync(cancellationToken);

        return await BuildDetailAsync(user.Id, cancellationToken);
    }

    public async Task<UserDetailDto> ReplaceUserRolesAsync(
        int userId,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var user =
            await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException($"User {userId} was not found.");

        EnforceConcurrency(user, request.ConcurrencyStamp);

        var desiredIds = request.RoleIds.Distinct().ToList();
        await EnsureRolesExistAsync(desiredIds, cancellationToken);

        var current = await context
            .UserRoles.Where(ur => ur.UserId == userId)
            .ToListAsync(cancellationToken);

        var currentIds = current.Select(ur => ur.RoleId).ToHashSet();

        var toAdd = desiredIds.Where(id => !currentIds.Contains(id)).ToList();
        var toRemove = current.Where(ur => !desiredIds.Contains(ur.RoleId)).ToList();

        await EnsureLastAdminNotRemovedAsync(user, toRemove, cancellationToken);

        foreach (var assignment in toRemove)
        {
            context.UserRoles.Remove(assignment);
        }

        foreach (var roleId in toAdd)
        {
            context.UserRoles.Add(new AppUserRole { UserId = userId, RoleId = roleId });
        }

        user.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        AccessAudit.Record(
            context,
            "user.roles.replaced",
            "User",
            user.UserName,
            currentUserService,
            timeProvider,
            reason: request.Reason,
            details: new { added = toAdd.Count, removed = toRemove.Count }
        );

        await RevokeSessionsForUserAsync(userId, "User roles changed.", cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return await BuildDetailAsync(userId, cancellationToken);
    }

    public async Task<UserDetailDto> SetUserStatusAsync(
        int userId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var user =
            await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException($"User {userId} was not found.");

        EnforceConcurrency(user, request.ConcurrencyStamp);

        if (user.IsActive == request.IsActive)
        {
            return await BuildDetailAsync(userId, cancellationToken);
        }

        if (!request.IsActive)
        {
            await EnsureNotLastActiveAdminAsync(user, cancellationToken);
        }

        user.IsActive = request.IsActive;
        user.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        AccessAudit.Record(
            context,
            request.IsActive ? "user.activated" : "user.suspended",
            "User",
            user.UserName,
            currentUserService,
            timeProvider,
            reason: request.Reason
        );

        if (!request.IsActive)
        {
            await RevokeSessionsForUserAsync(
                userId,
                request.Reason ?? "User suspended.",
                cancellationToken
            );
        }

        await context.SaveChangesAsync(cancellationToken);

        return await BuildDetailAsync(userId, cancellationToken);
    }

    public async Task RevokeUserSessionsAsync(
        int userId,
        string? reason,
        CancellationToken cancellationToken = default
    )
    {
        var user =
            await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException($"User {userId} was not found.");

        AccessAudit.Record(
            context,
            "user.sessions.revoked",
            "User",
            user.UserName,
            currentUserService,
            timeProvider,
            reason: reason
        );

        await RevokeSessionsForUserAsync(
            userId,
            reason ?? "Sessions revoked by administrator.",
            cancellationToken
        );
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<EffectiveApplicationDto>> GetEffectiveAccessAsync(
        int userId,
        CancellationToken cancellationToken = default
    )
    {
        var grants = await context
            .UserRoles.AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .SelectMany(ur => ur.Role.RoleEntitlements)
            .Where(re => re.Entitlement.IsActive && re.Entitlement.ApplicationModule.IsActive)
            .Select(re => new
            {
                ApplicationCode = re.Entitlement.ApplicationModule.Code,
                ApplicationName = re.Entitlement.ApplicationModule.Name,
                EntitlementCode = re.Entitlement.Code,
                EntitlementName = re.Entitlement.Name,
                RoleName = re.Role.Name,
            })
            .ToListAsync(cancellationToken);

        return grants
            .GroupBy(grant => grant.ApplicationCode)
            .OrderBy(group => group.Key)
            .Select(group => new EffectiveApplicationDto(
                group.First().ApplicationCode,
                group.First().ApplicationName,
                group
                    .GroupBy(grant => grant.EntitlementCode)
                    .Select(entitlementGroup => new EffectiveEntitlementDto(
                        entitlementGroup.Key,
                        entitlementGroup.First().EntitlementName,
                        entitlementGroup
                            .Select(grant => grant.RoleName)
                            .Distinct()
                            .OrderBy(name => name)
                            .ToList()
                    ))
                    .OrderBy(entitlement => entitlement.Code)
                    .ToList()
            ))
            .ToList();
    }

    private async Task<UserDetailDto> BuildDetailAsync(
        int userId,
        CancellationToken cancellationToken
    )
    {
        var user = await context
            .Users.AsNoTracking()
            .Select(user => new
            {
                user.Id,
                user.UserName,
                user.DisplayName,
                user.ShortName,
                user.ContactNumber,
                user.Email,
                user.IsActive,
                user.MustChangePassword,
                user.LastLoginAtUtc,
                user.ConcurrencyStamp,
            })
            .FirstAsync(user => user.Id == userId, cancellationToken);

        var roles = await context
            .UserRoles.AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .OrderBy(ur => ur.Role.Name)
            .Select(ur => new UserRoleDto(ur.Role.Id, ur.Role.Name, ur.Role.Description))
            .ToListAsync(cancellationToken);

        var effectiveAccess = await GetEffectiveAccessAsync(userId, cancellationToken);

        return new UserDetailDto(
            user.Id,
            user.UserName,
            user.DisplayName,
            user.ShortName,
            user.ContactNumber,
            user.Email,
            user.IsActive,
            user.MustChangePassword,
            user.LastLoginAtUtc,
            user.ConcurrencyStamp,
            roles,
            effectiveAccess
        );
    }

    private async Task EnsureRolesExistAsync(
        IReadOnlyList<int> roleIds,
        CancellationToken cancellationToken
    )
    {
        if (roleIds.Count == 0)
        {
            return;
        }

        var count = await context.Roles.CountAsync(
            role => roleIds.Contains(role.Id),
            cancellationToken
        );

        if (count != roleIds.Count)
        {
            throw new ValidationException("One or more roles were not found.");
        }
    }

    private async Task EnsureLastAdminNotRemovedAsync(
        AppUser user,
        IReadOnlyList<AppUserRole> toRemove,
        CancellationToken cancellationToken
    )
    {
        if (toRemove.Count == 0)
        {
            return;
        }

        var adminRoleId = await context
            .Roles.Where(role => role.NormalizedName == AdminRoleName)
            .Select(role => (int?)role.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var removesAdmin = adminRoleId is { } id && toRemove.Any(ur => ur.RoleId == id);

        if (!removesAdmin)
        {
            return;
        }

        await EnsureNotLastActiveAdminAsync(user, cancellationToken);
    }

    private async Task EnsureNotLastActiveAdminAsync(
        AppUser user,
        CancellationToken cancellationToken
    )
    {
        var isAdmin = await context.UserRoles.AnyAsync(
            ur => ur.UserId == user.Id && ur.Role.NormalizedName == AdminRoleName,
            cancellationToken
        );

        if (!isAdmin)
        {
            return;
        }

        var otherActiveAdmin = await context.Users.AnyAsync(
            other =>
                other.Id != user.Id
                && other.IsActive
                && other.UserRoles.Any(ur => ur.Role.NormalizedName == AdminRoleName),
            cancellationToken
        );

        if (!otherActiveAdmin)
        {
            throw new ConflictException(
                "The last active administrator cannot be suspended or lose the Admin role."
            );
        }
    }

    private static void EnforceConcurrency(AppUser user, string? concurrencyStamp)
    {
        if (string.IsNullOrWhiteSpace(concurrencyStamp))
        {
            return;
        }

        if (!string.Equals(user.ConcurrencyStamp, concurrencyStamp, StringComparison.Ordinal))
        {
            throw new ConflictException(
                "The user was modified by another user. Refresh and retry."
            );
        }
    }

    private async Task RevokeSessionsForUserAsync(
        int userId,
        string reason,
        CancellationToken cancellationToken
    )
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var sessions = await context
            .UserSessions.Where(s => s.UserId == userId && s.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions)
        {
            session.RevokedAtUtc = now;
            session.RevocationReason = reason;
        }

        var tokens = await context
            .RefreshTokens.Where(t => t.UserId == userId && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.RevokedAtUtc = now;
            token.RevocationReason = reason;
        }
    }

    private static string NormalizeUserName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ValidationException("User name is required.");
        }

        var trimmed = value.Trim();

        if (trimmed.Length > 100)
        {
            throw new ValidationException("User name cannot exceed 100 characters.");
        }

        return trimmed.ToUpperInvariant();
    }

    private static string RequireInitialPassword(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ValidationException("Initial password is required.");
        }

        if (value.Length < MinPasswordLength)
        {
            throw new ValidationException(
                $"Initial password must be at least {MinPasswordLength} characters."
            );
        }

        return value;
    }
}
