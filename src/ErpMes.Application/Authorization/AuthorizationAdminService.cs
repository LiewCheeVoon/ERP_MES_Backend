using System.Text.RegularExpressions;
using ErpMes.Application.Authorization.Models;
using ErpMes.Application.Common.Abstractions;
using ErpMes.Application.Common.Exceptions;
using ErpMes.Application.Common.Interfaces;
using ErpMes.Application.Common.Models;
using ErpMes.Domain.Authorization;
using Microsoft.EntityFrameworkCore;

namespace ErpMes.Application.Authorization;

public sealed class AuthorizationAdminService(
    IErpMesDbContext context,
    ICurrentUserService currentUserService,
    TimeProvider timeProvider
) : IAuthorizationAdminService, IScopedService
{
    private static readonly string AdminRoleName = Roles.Admin.ToUpperInvariant();

    /// <summary>
    /// Administrative entitlements that cannot be disabled, deleted, or removed from the Admin
    /// role, so an administrator can never lock the organisation out of administration.
    /// </summary>
    private static readonly HashSet<string> ProtectedCoreCodes =
        new(StringComparer.Ordinal)
        {
            Entitlements.ManageEntitlements,
            Entitlements.AdminUsersManage,
            Entitlements.AdminRolesManage,
            Entitlements.AdminCatalogManage,
        };

    private static bool IsProtectedCode(string code) => ProtectedCoreCodes.Contains(code);

    private static readonly Regex ApplicationCodePattern = new(
        "^[a-z][a-z0-9]*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    private static readonly Regex EntitlementCodePattern = new(
        "^[a-z][a-z0-9]*(\\.[a-z][a-z0-9]*)+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    public async Task<IReadOnlyList<ApplicationDto>> GetApplicationsAsync(
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .Applications.AsNoTracking()
            .OrderBy(a => a.Code)
            .Select(a => new ApplicationDto(a.Id, a.Code, a.Name, a.Description, a.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<ApplicationDto> CreateApplicationAsync(
        CreateApplicationRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var code = NormalizeApplicationCode(request.Code);
        var name = RequireName(request.Name, "Application name");

        var exists = await context.Applications.AnyAsync(
            a => a.Code == code,
            cancellationToken
        );

        if (exists)
        {
            throw new ConflictException($"Application '{code}' already exists.");
        }

        var application = new ApplicationModule
        {
            Code = code,
            Name = name,
            Description = NormalizeDescription(request.Description),
            IsActive = true,
        };

        context.Applications.Add(application);
        RecordAudit("application.created", "Application", application.Code);
        await context.SaveChangesAsync(cancellationToken);

        return Map(application);
    }

    public async Task<ApplicationDto> UpdateApplicationAsync(
        int id,
        UpdateApplicationRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var application =
            await context.Applications.FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Application {id} was not found.");

        var wasActive = application.IsActive;

        application.Name = RequireName(request.Name, "Application name");
        application.Description = NormalizeDescription(request.Description);
        application.IsActive = request.IsActive;

        if (wasActive && !request.IsActive)
        {
            await RevokeSessionsForApplicationAsync(
                application.Id,
                "Application disabled.",
                cancellationToken
            );
        }

        RecordAudit(
            "application.updated",
            "Application",
            application.Code,
            new { request.IsActive, request.Name }
        );

        await context.SaveChangesAsync(cancellationToken);

        return Map(application);
    }

    public async Task DeleteApplicationAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        var application =
            await context.Applications.FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Application {id} was not found.");

        var hasEntitlements = await context.Entitlements.AnyAsync(
            e => e.ApplicationModuleId == id,
            cancellationToken
        );

        if (hasEntitlements)
        {
            throw new ConflictException(
                "The application cannot be deleted while it still has entitlements."
            );
        }

        context.Applications.Remove(application);
        RecordAudit("application.deleted", "Application", application.Code);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<EntitlementDto>> GetEntitlementsAsync(
        int? applicationModuleId,
        CancellationToken cancellationToken = default
    )
    {
        var query = context.Entitlements.AsNoTracking();

        if (applicationModuleId is { } id)
        {
            query = query.Where(e => e.ApplicationModuleId == id);
        }

        return await query
            .OrderBy(e => e.Code)
            .Select(e => new EntitlementDto(
                e.Id,
                e.ApplicationModuleId,
                e.Code,
                e.Name,
                e.Description,
                e.IsActive
            ))
            .ToListAsync(cancellationToken);
    }

    public async Task<EntitlementDto> CreateEntitlementAsync(
        CreateEntitlementRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var application =
            await context.Applications.FirstOrDefaultAsync(
                a => a.Id == request.ApplicationModuleId,
                cancellationToken
            )
            ?? throw new NotFoundException(
                $"Application {request.ApplicationModuleId} was not found."
            );

        var code = NormalizeEntitlementCode(request.Code, application.Code);
        var name = RequireName(request.Name, "Entitlement name");

        var exists = await context.Entitlements.AnyAsync(e => e.Code == code, cancellationToken);

        if (exists)
        {
            throw new ConflictException($"Entitlement '{code}' already exists.");
        }

        var entitlement = new Entitlement
        {
            ApplicationModuleId = application.Id,
            Code = code,
            Name = name,
            Description = NormalizeDescription(request.Description),
            IsActive = true,
        };

        context.Entitlements.Add(entitlement);
        RecordAudit("entitlement.created", "Entitlement", entitlement.Code);
        await context.SaveChangesAsync(cancellationToken);

        return Map(entitlement);
    }

    public async Task<EntitlementDto> UpdateEntitlementAsync(
        int id,
        UpdateEntitlementRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var entitlement =
            await context.Entitlements.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Entitlement {id} was not found.");

        if (IsProtectedCode(entitlement.Code) && !request.IsActive)
        {
            throw new ValidationException("This administrative entitlement cannot be disabled.");
        }

        var wasActive = entitlement.IsActive;

        entitlement.Name = RequireName(request.Name, "Entitlement name");
        entitlement.Description = NormalizeDescription(request.Description);
        entitlement.IsActive = request.IsActive;

        if (wasActive && !request.IsActive)
        {
            await RevokeSessionsForEntitlementAsync(
                entitlement.Id,
                "Entitlement disabled.",
                cancellationToken
            );
        }

        RecordAudit(
            "entitlement.updated",
            "Entitlement",
            entitlement.Code,
            new { request.IsActive, request.Name }
        );

        await context.SaveChangesAsync(cancellationToken);

        return Map(entitlement);
    }

    public async Task DeleteEntitlementAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        var entitlement =
            await context.Entitlements.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Entitlement {id} was not found.");

        if (IsProtectedCode(entitlement.Code))
        {
            throw new ValidationException("This administrative entitlement cannot be deleted.");
        }

        await RevokeSessionsForEntitlementAsync(
            entitlement.Id,
            "Entitlement removed.",
            cancellationToken
        );

        var assignments = await context
            .RoleEntitlements.Where(re => re.EntitlementId == id)
            .ToListAsync(cancellationToken);

        foreach (var assignment in assignments)
        {
            context.RoleEntitlements.Remove(assignment);
        }

        context.Entitlements.Remove(entitlement);

        RecordAudit(
            "entitlement.deleted",
            "Entitlement",
            entitlement.Code
        );

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .Roles.AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new RoleDto(
                r.Id,
                r.Name,
                r.Description,
                r.UserRoles.Count,
                r.RoleEntitlements.Count
            ))
            .ToListAsync(cancellationToken);
    }

    public async Task<RoleDetailDto> GetRoleAsync(
        int roleId,
        CancellationToken cancellationToken = default
    )
    {
        var role =
            await context
                .Roles.AsNoTracking()
                .Where(r => r.Id == roleId)
                .Select(r => new RoleDetailDto(
                    r.Id,
                    r.Name,
                    r.Description,
                    r.UserRoles.Count,
                    r.RoleEntitlements.Count,
                    r.ConcurrencyStamp
                ))
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Role {roleId} was not found.");

        return role;
    }

    public async Task<RoleDetailDto> CreateRoleAsync(
        CreateRoleRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var name = RequireName(request.Name, "Role name");
        var normalizedName = name.ToUpperInvariant();

        var exists = await context.Roles.AnyAsync(
            r => r.NormalizedName == normalizedName,
            cancellationToken
        );

        if (exists)
        {
            throw new ConflictException($"Role '{name}' already exists.");
        }

        var role = new ErpMes.Domain.Auth.AppRole
        {
            Name = name,
            NormalizedName = normalizedName,
            Description = NormalizeDescription(request.Description),
            ConcurrencyStamp = Guid.NewGuid().ToString("N"),
        };

        context.Roles.Add(role);
        RecordAudit("role.created", "Role", role.Name);
        await context.SaveChangesAsync(cancellationToken);

        return await GetRoleAsync(role.Id, cancellationToken);
    }

    public async Task<RoleDetailDto> UpdateRoleAsync(
        int roleId,
        UpdateRoleRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var role =
            await context.Roles.FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken)
            ?? throw new NotFoundException($"Role {roleId} was not found.");

        EnforceConcurrency(role, request.ConcurrencyStamp);

        var name = RequireName(request.Name, "Role name");
        var normalizedName = name.ToUpperInvariant();

        if (role.NormalizedName != normalizedName)
        {
            if (Roles.IsBuiltIn(role.Name))
            {
                throw new ValidationException("Built-in roles cannot be renamed.");
            }

            var exists = await context.Roles.AnyAsync(
                r => r.NormalizedName == normalizedName && r.Id != roleId,
                cancellationToken
            );

            if (exists)
            {
                throw new ConflictException($"Role '{name}' already exists.");
            }

            role.Name = name;
            role.NormalizedName = normalizedName;
        }

        role.Description = NormalizeDescription(request.Description);
        role.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        RecordAudit("role.updated", "Role", role.Name);
        await context.SaveChangesAsync(cancellationToken);

        return await GetRoleAsync(role.Id, cancellationToken);
    }

    public async Task DeleteRoleAsync(int roleId, CancellationToken cancellationToken = default)
    {
        var role =
            await context.Roles.FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken)
            ?? throw new NotFoundException($"Role {roleId} was not found.");

        if (Roles.IsBuiltIn(role.Name))
        {
            throw new ConflictException("Built-in roles cannot be deleted.");
        }

        var memberCount = await context.UserRoles.CountAsync(
            ur => ur.RoleId == roleId,
            cancellationToken
        );

        if (memberCount > 0)
        {
            throw new ConflictException(
                "The role cannot be deleted while users are still assigned to it."
            );
        }

        context.Roles.Remove(role);
        RecordAudit("role.deleted", "Role", role.Name);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RoleMemberDto>> GetRoleMembersAsync(
        int roleId,
        CancellationToken cancellationToken = default
    )
    {
        if (!await context.Roles.AnyAsync(r => r.Id == roleId, cancellationToken))
        {
            throw new NotFoundException($"Role {roleId} was not found.");
        }

        return await context
            .UserRoles.AsNoTracking()
            .Where(ur => ur.RoleId == roleId)
            .OrderBy(ur => ur.User.DisplayName)
            .Select(ur => new RoleMemberDto(
                ur.User.Id,
                ur.User.UserName,
                ur.User.DisplayName,
                ur.User.IsActive
            ))
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<AuditEntryDto>> GetAuditEntriesAsync(
        AuditListRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var page = Math.Max(1, request.Page);
        var pageSize =
            request.PageSize <= 0 ? 20 : Math.Min(request.PageSize, 100);

        var query = context.AccessAuditEntries.AsNoTracking();

        var search = request.Search?.Trim();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(entry =>
                (entry.ActorUserName != null && entry.ActorUserName.Contains(search))
                || (entry.TargetKey != null && entry.TargetKey.Contains(search))
                || entry.Action.Contains(search)
            );
        }

        if (!string.IsNullOrWhiteSpace(request.Action))
        {
            var action = request.Action.Trim();
            query = query.Where(entry => entry.Action == action);
        }

        if (!string.IsNullOrWhiteSpace(request.TargetType))
        {
            var targetType = request.TargetType.Trim();
            query = query.Where(entry => entry.TargetType == targetType);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(entry => entry.OccurredAtUtc)
            .ThenByDescending(entry => entry.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(entry => new AuditEntryDto(
                entry.Id,
                entry.Action,
                entry.ActorUserName,
                entry.TargetType,
                entry.TargetKey,
                entry.Reason,
                entry.DetailsJson,
                entry.OccurredAtUtc
            ))
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditEntryDto>(items, page, pageSize, totalCount);
    }

    public async Task<RoleEntitlementsDto> GetRoleEntitlementsAsync(
        int roleId,
        CancellationToken cancellationToken = default
    )
    {
        var role =
            await context
                .Roles.AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken)
            ?? throw new NotFoundException($"Role {roleId} was not found.");

        var entitlements = await context
            .RoleEntitlements.AsNoTracking()
            .Where(re => re.RoleId == roleId)
            .OrderBy(re => re.Entitlement.Code)
            .Select(re => new EntitlementDto(
                re.Entitlement.Id,
                re.Entitlement.ApplicationModuleId,
                re.Entitlement.Code,
                re.Entitlement.Name,
                re.Entitlement.Description,
                re.Entitlement.IsActive
            ))
            .ToListAsync(cancellationToken);

        return new RoleEntitlementsDto(role.Id, role.Name, entitlements);
    }

    public async Task<RoleEntitlementsDto> ReplaceRoleEntitlementsAsync(
        int roleId,
        UpdateRoleEntitlementsRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var role =
            await context.Roles.FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken)
            ?? throw new NotFoundException($"Role {roleId} was not found.");

        var desiredIds = request.EntitlementIds.Distinct().ToList();

        var entitlements = await context
            .Entitlements.Where(e => desiredIds.Contains(e.Id))
            .ToListAsync(cancellationToken);

        if (entitlements.Count != desiredIds.Count)
        {
            throw new ValidationException("One or more entitlements were not found.");
        }

        await EnsureAdminKeepsManageAsync(role, desiredIds, cancellationToken);

        var current = await context
            .RoleEntitlements.Where(re => re.RoleId == roleId)
            .ToListAsync(cancellationToken);

        var currentIds = current.Select(re => re.EntitlementId).ToHashSet();

        var toAdd = desiredIds.Where(id => !currentIds.Contains(id)).ToList();
        var toRemove = current.Where(re => !desiredIds.Contains(re.EntitlementId)).ToList();

        if (toAdd.Count == 0 && toRemove.Count == 0)
        {
            return await GetRoleEntitlementsAsync(roleId, cancellationToken);
        }

        foreach (var assignment in toRemove)
        {
            context.RoleEntitlements.Remove(assignment);
        }

        foreach (var entitlementId in toAdd)
        {
            context.RoleEntitlements.Add(
                new RoleEntitlement { RoleId = roleId, EntitlementId = entitlementId }
            );
        }

        await RevokeSessionsForRoleAsync(
            roleId,
            "Role entitlements changed.",
            cancellationToken
        );

        RecordAudit(
            "role.entitlements.replaced",
            "Role",
            role.Name,
            new
            {
                added = toAdd.Count,
                removed = toRemove.Count,
            }
        );

        await context.SaveChangesAsync(cancellationToken);

        return await GetRoleEntitlementsAsync(roleId, cancellationToken);
    }

    public async Task<RoleEntitlementsDto> AddRoleEntitlementAsync(
        int roleId,
        int entitlementId,
        CancellationToken cancellationToken = default
    )
    {
        var role =
            await context.Roles.FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken)
            ?? throw new NotFoundException($"Role {roleId} was not found.");

        var entitlement =
            await context.Entitlements.FirstOrDefaultAsync(
                e => e.Id == entitlementId,
                cancellationToken
            )
            ?? throw new NotFoundException($"Entitlement {entitlementId} was not found.");

        var existing = await context
            .RoleEntitlements.FirstOrDefaultAsync(
                re => re.RoleId == roleId && re.EntitlementId == entitlementId,
                cancellationToken
            );

        if (existing is not null)
        {
            return await GetRoleEntitlementsAsync(role.Id, cancellationToken);
        }

        context.RoleEntitlements.Add(
            new RoleEntitlement { RoleId = roleId, EntitlementId = entitlementId }
        );

        await RevokeSessionsForRoleAsync(
            roleId,
            "Role entitlements changed.",
            cancellationToken
        );

        RecordAudit(
            "role.entitlements.added",
            "Role",
            role.Name,
            new { entitlement.Code }
        );

        await context.SaveChangesAsync(cancellationToken);

        return await GetRoleEntitlementsAsync(roleId, cancellationToken);
    }

    public async Task<RoleEntitlementsDto> RemoveRoleEntitlementAsync(
        int roleId,
        int entitlementId,
        CancellationToken cancellationToken = default
    )
    {
        var role =
            await context.Roles.FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken)
            ?? throw new NotFoundException($"Role {roleId} was not found.");

        var entitlement =
            await context.Entitlements.FirstOrDefaultAsync(
                e => e.Id == entitlementId,
                cancellationToken
            )
            ?? throw new NotFoundException($"Entitlement {entitlementId} was not found.");

        if (role.NormalizedName == AdminRoleName && IsProtectedCode(entitlement.Code))
        {
            throw new ValidationException(
                "This administrative entitlement cannot be removed from the Admin role."
            );
        }

        var assignment = await context
            .RoleEntitlements.FirstOrDefaultAsync(
                re => re.RoleId == roleId && re.EntitlementId == entitlementId,
                cancellationToken
            )
            ?? throw new NotFoundException("The role does not have this entitlement.");

        context.RoleEntitlements.Remove(assignment);

        await RevokeSessionsForRoleAsync(
            roleId,
            "Role entitlements changed.",
            cancellationToken
        );

        RecordAudit(
            "role.entitlements.removed",
            "Role",
            role.Name,
            new { entitlement.Code }
        );

        await context.SaveChangesAsync(cancellationToken);

        return await GetRoleEntitlementsAsync(roleId, cancellationToken);
    }

    private async Task EnsureAdminKeepsManageAsync(
        ErpMes.Domain.Auth.AppRole role,
        IReadOnlyCollection<int> desiredIds,
        CancellationToken cancellationToken
    )
    {
        if (role.NormalizedName != AdminRoleName)
        {
            return;
        }

        var protectedIds = await context
            .Entitlements.Where(e => ProtectedCoreCodes.Contains(e.Code))
            .Select(e => (int?)e.Id)
            .ToListAsync(cancellationToken);

        if (protectedIds.Any(id => id is null || !desiredIds.Contains(id.Value)))
        {
            throw new ValidationException(
                "Administrative entitlements cannot be removed from the Admin role."
            );
        }
    }

    private async Task RevokeSessionsForRoleAsync(
        int roleId,
        string reason,
        CancellationToken cancellationToken
    )
    {
        var userIds = await context
            .UserRoles.Where(ur => ur.RoleId == roleId)
            .Select(ur => ur.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

        await RevokeSessionsForUsersAsync(userIds, reason, cancellationToken);
    }

    private async Task RevokeSessionsForApplicationAsync(
        int applicationModuleId,
        string reason,
        CancellationToken cancellationToken
    )
    {
        var userIds = await context
            .UserRoles.Where(ur =>
                ur.Role.RoleEntitlements.Any(re =>
                    re.Entitlement.ApplicationModuleId == applicationModuleId
                )
            )
            .Select(ur => ur.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

        await RevokeSessionsForUsersAsync(userIds, reason, cancellationToken);
    }

    private async Task RevokeSessionsForEntitlementAsync(
        int entitlementId,
        string reason,
        CancellationToken cancellationToken
    )
    {
        var userIds = await context
            .UserRoles.Where(ur =>
                ur.Role.RoleEntitlements.Any(re => re.EntitlementId == entitlementId)
            )
            .Select(ur => ur.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

        await RevokeSessionsForUsersAsync(userIds, reason, cancellationToken);
    }

    private async Task RevokeSessionsForUsersAsync(
        List<int> userIds,
        string reason,
        CancellationToken cancellationToken
    )
    {
        if (userIds.Count == 0)
        {
            return;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var sessions = await context
            .UserSessions.Where(s => userIds.Contains(s.UserId) && s.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions)
        {
            session.RevokedAtUtc = now;
            session.RevocationReason = reason;
        }

        var tokens = await context
            .RefreshTokens.Where(t => userIds.Contains(t.UserId) && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.RevokedAtUtc = now;
            token.RevocationReason = reason;
        }
    }

    private static ApplicationDto Map(ApplicationModule application) =>
        new(application.Id, application.Code, application.Name, application.Description, application.IsActive);

    private static EntitlementDto Map(Entitlement entitlement) =>
        new(
            entitlement.Id,
            entitlement.ApplicationModuleId,
            entitlement.Code,
            entitlement.Name,
            entitlement.Description,
            entitlement.IsActive
        );

    private static string NormalizeApplicationCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ValidationException("Application code is required.");
        }

        var normalized = code.Trim().ToLowerInvariant();

        if (!ApplicationCodePattern.IsMatch(normalized))
        {
            throw new ValidationException(
                "Application code must be lowercase letters and digits, starting with a letter."
            );
        }

        if (normalized.Length > 50)
        {
            throw new ValidationException("Application code cannot exceed 50 characters.");
        }

        return normalized;
    }

    private static string NormalizeEntitlementCode(string code, string applicationCode)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ValidationException("Entitlement code is required.");
        }

        var normalized = code.Trim().ToLowerInvariant();

        if (!EntitlementCodePattern.IsMatch(normalized))
        {
            throw new ValidationException(
                "Entitlement code must be hierarchical lowercase segments separated by dots."
            );
        }

        if (!normalized.StartsWith(applicationCode + ".", StringComparison.Ordinal))
        {
            throw new ValidationException(
                $"Entitlement code must start with '{applicationCode}.'."
            );
        }

        if (normalized.Length > 200)
        {
            throw new ValidationException("Entitlement code cannot exceed 200 characters.");
        }

        return normalized;
    }

    private static string RequireName(string name, string label)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException($"{label} is required.");
        }

        var trimmed = name.Trim();

        if (trimmed.Length > 200)
        {
            throw new ValidationException($"{label} cannot exceed 200 characters.");
        }

        return trimmed;
    }

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var trimmed = description.Trim();

        if (trimmed.Length > 1000)
        {
            throw new ValidationException("Description cannot exceed 1000 characters.");
        }

        return trimmed;
    }

    private static void EnforceConcurrency(
        ErpMes.Domain.Auth.AppRole role,
        string? concurrencyStamp
    )
    {
        if (string.IsNullOrWhiteSpace(concurrencyStamp))
        {
            return;
        }

        if (!string.Equals(role.ConcurrencyStamp, concurrencyStamp, StringComparison.Ordinal))
        {
            throw new ConflictException(
                "The role was modified by another user. Refresh and retry."
            );
        }
    }

    private void RecordAudit(
        string action,
        string targetType,
        string? targetKey,
        object? details = null
    ) =>
        AccessAudit.Record(
            context,
            action,
            targetType,
            targetKey,
            currentUserService,
            timeProvider,
            details: details
        );
}
