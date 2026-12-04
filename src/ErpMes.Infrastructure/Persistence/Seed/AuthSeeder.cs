using ErpMes.Application.Auth;
using ErpMes.Application.Auth.Options;
using ErpMes.Application.Authorization;
using ErpMes.Domain.Auth;
using ErpMes.Domain.Authorization;
using ErpMes.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ErpMes.Infrastructure.Persistence.Seed;

public sealed class AuthSeeder(
    ErpMesDbContext context,
    IPasswordHasher passwordHasher,
    IOptions<SeedOptions> seedOptions,
    ILogger<AuthSeeder> logger
)
{
    private static readonly (string Code, string Name)[] ApplicationDefinitions =
    {
        ("erp", "ERP"),
        ("mes", "MES"),
    };

    private static readonly (string ApplicationCode, string Code, string Name)[] EntitlementDefinitions =
    {
        ("erp", Entitlements.ManageEntitlements, "Manage entitlements"),
        ("erp", Entitlements.AdminUsersManage, "Manage users"),
        ("erp", Entitlements.AdminRolesManage, "Manage roles"),
        ("erp", Entitlements.AdminCatalogManage, "Manage applications and entitlements"),
        ("erp", Entitlements.AdminAuditRead, "Read the access audit trail"),
        ("erp", Entitlements.ProductsRead, "Read products"),
        ("erp", Entitlements.ProductsWrite, "Manage products"),
        ("erp", Entitlements.CustomersRead, "Read customers"),
        ("erp", Entitlements.CustomersWrite, "Manage customers"),
        ("erp", Entitlements.SuppliersRead, "Read suppliers"),
        ("erp", Entitlements.SuppliersWrite, "Manage suppliers"),
        ("erp", Entitlements.MasterCardsRead, "Read master cards"),
        ("erp", Entitlements.MasterCardsWrite, "Manage master cards"),
        ("erp", Entitlements.MasterCardsPricingRead, "Read master card pricing"),
        ("erp", Entitlements.MasterCardsPricingWrite, "Manage master card pricing"),
        ("mes", Entitlements.WorkOrdersRead, "Read work orders"),
        ("mes", Entitlements.WorkOrdersWrite, "Manage work orders"),
        ("mes", Entitlements.WorkOrdersRelease, "Release work orders"),
        ("mes", Entitlements.ProcessesRead, "Read processes"),
        ("mes", Entitlements.ProcessesWrite, "Manage processes"),
    };

    private static readonly (string Name, string Description, string[] Codes)[] RoleDefinitions =
    {
        (
            Roles.Admin,
            "Full access to every application.",
            new[]
            {
                Entitlements.ManageEntitlements,
                Entitlements.AdminUsersManage,
                Entitlements.AdminRolesManage,
                Entitlements.AdminCatalogManage,
                Entitlements.AdminAuditRead,
                Entitlements.ProductsRead,
                Entitlements.ProductsWrite,
                Entitlements.CustomersRead,
                Entitlements.CustomersWrite,
                Entitlements.SuppliersRead,
                Entitlements.SuppliersWrite,
                Entitlements.MasterCardsRead,
                Entitlements.MasterCardsWrite,
                Entitlements.MasterCardsPricingRead,
                Entitlements.MasterCardsPricingWrite,
                Entitlements.WorkOrdersRead,
                Entitlements.WorkOrdersWrite,
                Entitlements.WorkOrdersRelease,
                Entitlements.ProcessesRead,
                Entitlements.ProcessesWrite,
            }
        ),
        (
            Roles.Planner,
            "Plans products and releases work orders.",
            new[]
            {
                Entitlements.ProductsRead,
                Entitlements.ProductsWrite,
                Entitlements.CustomersRead,
                Entitlements.CustomersWrite,
                Entitlements.SuppliersRead,
                Entitlements.SuppliersWrite,
                Entitlements.MasterCardsRead,
                Entitlements.MasterCardsWrite,
                Entitlements.MasterCardsPricingRead,
                Entitlements.MasterCardsPricingWrite,
                Entitlements.WorkOrdersRead,
                Entitlements.WorkOrdersWrite,
                Entitlements.WorkOrdersRelease,
                Entitlements.ProcessesRead,
                Entitlements.ProcessesWrite,
            }
        ),
        (
            Roles.Operator,
            "Executes production work orders.",
            new[]
            {
                Entitlements.ProductsRead,
                Entitlements.CustomersRead,
                Entitlements.SuppliersRead,
                Entitlements.MasterCardsRead,
                Entitlements.WorkOrdersRead,
                Entitlements.WorkOrdersWrite,
                Entitlements.ProcessesRead,
            }
        ),
        (
            Roles.Quality,
            "Reviews products and work order quality.",
            new[]
            {
                Entitlements.ProductsRead,
                Entitlements.CustomersRead,
                Entitlements.SuppliersRead,
                Entitlements.MasterCardsRead,
                Entitlements.WorkOrdersRead,
                Entitlements.ProcessesRead,
            }
        ),
        (
            Roles.Viewer,
            "Read-only access.",
            new[]
            {
                Entitlements.ProductsRead,
                Entitlements.CustomersRead,
                Entitlements.SuppliersRead,
                Entitlements.MasterCardsRead,
                Entitlements.WorkOrdersRead,
                Entitlements.ProcessesRead,
            }
        ),
    };

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var applications = await EnsureApplicationsAsync(cancellationToken);
        var entitlements = await EnsureEntitlementsAsync(applications, cancellationToken);
        var roles = await EnsureRolesAsync(cancellationToken);

        await EnsureRoleEntitlementsAsync(roles, entitlements, cancellationToken);
        await EnsureAdminUserAsync(roles, cancellationToken);
    }

    private async Task<Dictionary<string, ApplicationModule>> EnsureApplicationsAsync(
        CancellationToken cancellationToken
    )
    {
        var result = new Dictionary<string, ApplicationModule>(StringComparer.Ordinal);

        foreach (var definition in ApplicationDefinitions)
        {
            var application = await context.Applications.FirstOrDefaultAsync(
                a => a.Code == definition.Code,
                cancellationToken
            );

            if (application is null)
            {
                application = new ApplicationModule
                {
                    Code = definition.Code,
                    Name = definition.Name,
                    IsActive = true,
                };

                context.Applications.Add(application);
                logger.LogInformation("Seeding application {Code}.", definition.Code);
            }

            result[definition.Code] = application;
        }

        await context.SaveChangesAsync(cancellationToken);
        return result;
    }

    private async Task<Dictionary<string, Entitlement>> EnsureEntitlementsAsync(
        IReadOnlyDictionary<string, ApplicationModule> applications,
        CancellationToken cancellationToken
    )
    {
        var result = new Dictionary<string, Entitlement>(StringComparer.Ordinal);

        foreach (var definition in EntitlementDefinitions)
        {
            var entitlement = await context.Entitlements.FirstOrDefaultAsync(
                e => e.Code == definition.Code,
                cancellationToken
            );

            if (entitlement is null)
            {
                entitlement = new Entitlement
                {
                    ApplicationModuleId = applications[definition.ApplicationCode].Id,
                    Code = definition.Code,
                    Name = definition.Name,
                    IsActive = true,
                };

                context.Entitlements.Add(entitlement);
                logger.LogInformation("Seeding entitlement {Code}.", definition.Code);
            }

            result[definition.Code] = entitlement;
        }

        await context.SaveChangesAsync(cancellationToken);
        return result;
    }

    private async Task<Dictionary<string, AppRole>> EnsureRolesAsync(
        CancellationToken cancellationToken
    )
    {
        var result = new Dictionary<string, AppRole>(StringComparer.OrdinalIgnoreCase);

        foreach (var definition in RoleDefinitions)
        {
            var normalizedName = definition.Name.ToUpperInvariant();

            var role = await context.Roles.FirstOrDefaultAsync(
                r => r.NormalizedName == normalizedName,
                cancellationToken
            );

            if (role is null)
            {
                role = new AppRole
                {
                    Name = definition.Name,
                    NormalizedName = normalizedName,
                    Description = definition.Description,
                };

                context.Roles.Add(role);
                logger.LogInformation("Seeding role {Role}.", definition.Name);
            }

            result[definition.Name] = role;
        }

        await context.SaveChangesAsync(cancellationToken);
        return result;
    }

    private async Task EnsureRoleEntitlementsAsync(
        IReadOnlyDictionary<string, AppRole> roles,
        IReadOnlyDictionary<string, Entitlement> entitlements,
        CancellationToken cancellationToken
    )
    {
        var roleIds = roles.Values.Select(r => r.Id).ToList();

        var existing = await context
            .RoleEntitlements.Where(re => roleIds.Contains(re.RoleId))
            .ToListAsync(cancellationToken);

        // Grants an administrator removed are soft-deleted but still carry the seeded flag.
        // Track them so a Development restart does not silently restore the removal.
        var removedSeededKeys = await context
            .RoleEntitlements.IgnoreQueryFilters()
            .Where(re => roleIds.Contains(re.RoleId) && re.IsDeleted && re.IsSeeded)
            .Select(re => new { re.RoleId, re.EntitlementId })
            .ToListAsync(cancellationToken);

        var removedSeeded = removedSeededKeys
            .Select(re => (re.RoleId, re.EntitlementId))
            .ToHashSet();

        foreach (var definition in RoleDefinitions)
        {
            var role = roles[definition.Name];

            foreach (var code in definition.Codes)
            {
                if (!entitlements.TryGetValue(code, out var entitlement))
                {
                    continue;
                }

                var existingGrant = existing.FirstOrDefault(re =>
                    re.RoleId == role.Id && re.EntitlementId == entitlement.Id
                );

                if (existingGrant is not null)
                {
                    // Backfill grants created before seeded tracking was introduced.
                    existingGrant.IsSeeded = true;
                    continue;
                }

                if (removedSeeded.Contains((role.Id, entitlement.Id)))
                {
                    continue;
                }

                context.RoleEntitlements.Add(
                    new RoleEntitlement
                    {
                        RoleId = role.Id,
                        EntitlementId = entitlement.Id,
                        IsSeeded = true,
                    }
                );
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureAdminUserAsync(
        IReadOnlyDictionary<string, AppRole> roles,
        CancellationToken cancellationToken
    )
    {
        var options = seedOptions.Value;

        if (string.IsNullOrWhiteSpace(options.AdminPassword))
        {
            logger.LogWarning(
                "Seed:AdminPassword is not configured. Skipping development admin user creation."
            );
            return;
        }

        var userName = options.AdminUserName.Trim();
        var normalizedUserName = userName.ToUpperInvariant();

        var admin = await context.Users.FirstOrDefaultAsync(
            u => u.NormalizedUserName == normalizedUserName,
            cancellationToken
        );

        if (admin is null)
        {
            var email = string.IsNullOrWhiteSpace(options.AdminEmail)
                ? null
                : options.AdminEmail.Trim();

            admin = new AppUser
            {
                UserName = userName,
                NormalizedUserName = normalizedUserName,
                Email = email,
                NormalizedEmail = email?.ToUpperInvariant(),
                DisplayName = options.AdminDisplayName.Trim(),
                SecurityStamp = Guid.NewGuid().ToString("N"),
                IsActive = true,
            };

            admin.PasswordHash = passwordHasher.HashPassword(admin, options.AdminPassword);

            context.Users.Add(admin);
            await context.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Seeded development admin user {UserName}.", admin.UserName);
        }

        var adminRole = roles[Roles.Admin];

        var existingAssignment = await context
            .UserRoles.IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                ur => ur.UserId == admin.Id && ur.RoleId == adminRole.Id,
                cancellationToken
            );

        if (existingAssignment is not null)
        {
            // Backfill assignments created before seeded tracking was introduced, but do not
            // restore an assignment the administrator removed (it is now soft-deleted).
            if (!existingAssignment.IsDeleted)
            {
                existingAssignment.IsSeeded = true;
            }

            return;
        }

        context.UserRoles.Add(
            new AppUserRole { UserId = admin.Id, RoleId = adminRole.Id, IsSeeded = true }
        );
        await context.SaveChangesAsync(cancellationToken);
    }
}
