using ErpMes.Application.Auth.Models;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using ErpMes.Application.Common.Exceptions;
using ErpMes.Infrastructure.Persistence;
using ErpMes.Testing;
using ErpMes.Testing.Database;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ErpMes.Application.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class AuthorizationAdminServiceTests(SqlServerFixture fixture)
    : DatabaseTestBase(fixture)
{
    [Fact]
    public async Task CreateApplicationAndEntitlement_ValidatesCodesAndUniqueness()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);

        var application = await service.CreateApplicationAsync(
            new CreateApplicationRequest { Code = "wms", Name = "Warehouse" }
        );

        var entitlement = await service.CreateEntitlementAsync(
            new CreateEntitlementRequest
            {
                ApplicationModuleId = application.Id,
                Code = "wms.reports.read",
                Name = "Read reports",
            }
        );

        Assert.Equal("wms", application.Code);
        Assert.Equal("wms.reports.read", entitlement.Code);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateApplicationAsync(
                new CreateApplicationRequest { Code = "wms", Name = "Duplicate" }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateEntitlementAsync(
                new CreateEntitlementRequest
                {
                    ApplicationModuleId = application.Id,
                    Code = "erp.invalid",
                    Name = "Invalid",
                }
            )
        );
    }

    [Fact]
    public async Task CoreEntitlement_CannotBeDeletedDisabledOrRemovedFromAdmin()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);

        var manage = await context.Entitlements.SingleAsync(entitlement =>
            entitlement.Code == Entitlements.ManageEntitlements
        );
        var adminRole = await context.Roles.SingleAsync(role =>
            role.NormalizedName == Roles.Admin.ToUpperInvariant()
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.DeleteEntitlementAsync(manage.Id)
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.UpdateEntitlementAsync(
                manage.Id,
                new UpdateEntitlementRequest { Name = manage.Name, IsActive = false }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.RemoveRoleEntitlementAsync(adminRole.Id, manage.Id)
        );
    }

    [Fact]
    public async Task DeleteApplication_WithEntitlements_IsRejected()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);
        var erp = await context.Applications.SingleAsync(application =>
            application.Code == "erp"
        );

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.DeleteApplicationAsync(erp.Id)
        );
    }

    [Fact]
    public async Task RoleEntitlements_CanBeAddedRemovedAndReplaced()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);

        var viewerRole = await context.Roles.SingleAsync(role =>
            role.NormalizedName == "VIEWER"
        );
        var workOrdersWrite = await context.Entitlements.SingleAsync(entitlement =>
            entitlement.Code == Entitlements.WorkOrdersWrite
        );

        var added = await service.AddRoleEntitlementAsync(viewerRole.Id, workOrdersWrite.Id);
        Assert.Contains(
            added.Entitlements,
            entitlement => entitlement.Code == Entitlements.WorkOrdersWrite
        );

        var removed = await service.RemoveRoleEntitlementAsync(viewerRole.Id, workOrdersWrite.Id);
        Assert.DoesNotContain(
            removed.Entitlements,
            entitlement => entitlement.Code == Entitlements.WorkOrdersWrite
        );

        var current = await service.GetRoleEntitlementsAsync(viewerRole.Id);

        var replaced = await service.ReplaceRoleEntitlementsAsync(
            viewerRole.Id,
            new UpdateRoleEntitlementsRequest
            {
                EntitlementIds = current.Entitlements.Select(entitlement => entitlement.Id).ToArray(),
            }
        );

        Assert.Equal(current.Entitlements.Count, replaced.Entitlements.Count);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ReplaceRoleEntitlementsAsync(
                viewerRole.Id,
                new UpdateRoleEntitlementsRequest { EntitlementIds = [int.MaxValue] }
            )
        );
    }

    [Fact]
    public async Task ReplaceRoleEntitlements_CannotRemoveCoreEntitlementFromAdmin()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);

        var adminRole = await context.Roles.SingleAsync(role =>
            role.NormalizedName == Roles.Admin.ToUpperInvariant()
        );

        var adminEntitlements = await service.GetRoleEntitlementsAsync(adminRole.Id);

        var withoutManage = adminEntitlements
            .Entitlements.Where(entitlement =>
                entitlement.Code != Entitlements.ManageEntitlements
            )
            .Select(entitlement => entitlement.Id)
            .ToArray();

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ReplaceRoleEntitlementsAsync(
                adminRole.Id,
                new UpdateRoleEntitlementsRequest { EntitlementIds = withoutManage }
            )
        );
    }

    [Fact]
    public async Task RoleEntitlementChange_RevokesAffectedSessions()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        var login = await auth.LoginAsync(
            new LoginRequest
            {
                UserName = TestOptions.AdminUserName,
                Password = TestOptions.AdminPassword,
            },
            null
        );

        var adminRole = await context.Roles.SingleAsync(role =>
            role.NormalizedName == Roles.Admin.ToUpperInvariant()
        );
        var erp = await context.Applications.SingleAsync(application =>
            application.Code == "erp"
        );

        var reports = await service.CreateEntitlementAsync(
            new CreateEntitlementRequest
            {
                ApplicationModuleId = erp.Id,
                Code = "erp.reports.read",
                Name = "Read reports",
            }
        );

        await service.AddRoleEntitlementAsync(adminRole.Id, reports.Id);

        context.ChangeTracker.Clear();
        var session = await context.UserSessions.SingleAsync();

        Assert.NotNull(session.RevokedAtUtc);
        Assert.Equal("Role entitlements changed.", session.RevocationReason);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            auth.RefreshAsync(login.RefreshToken, null)
        );
    }

    [Fact]
    public async Task ApplicationDisable_RevokesAffectedSessions()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        await auth.LoginAsync(
            new LoginRequest
            {
                UserName = TestOptions.AdminUserName,
                Password = TestOptions.AdminPassword,
            },
            null
        );

        var erp = await context.Applications.SingleAsync(application =>
            application.Code == "erp"
        );

        await service.UpdateApplicationAsync(
            erp.Id,
            new UpdateApplicationRequest { Name = erp.Name, IsActive = false }
        );

        context.ChangeTracker.Clear();
        var session = await context.UserSessions.SingleAsync();

        Assert.NotNull(session.RevokedAtUtc);
        Assert.Equal("Application disabled.", session.RevocationReason);
    }

    [Fact]
    public async Task EntitlementDisable_RevokesAffectedSessions()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);
        var auth = TestAuthServiceFactory.Create(context, TimeProvider);

        await auth.LoginAsync(
            new LoginRequest
            {
                UserName = TestOptions.AdminUserName,
                Password = TestOptions.AdminPassword,
            },
            null
        );

        var productsRead = await context.Entitlements.SingleAsync(entitlement =>
            entitlement.Code == Entitlements.ProductsRead
        );

        await service.UpdateEntitlementAsync(
            productsRead.Id,
            new UpdateEntitlementRequest { Name = productsRead.Name, IsActive = false }
        );

        context.ChangeTracker.Clear();
        var session = await context.UserSessions.SingleAsync();

        Assert.NotNull(session.RevokedAtUtc);
        Assert.Equal("Entitlement disabled.", session.RevocationReason);
    }

    [Fact]
    public async Task Queries_ReturnSeededApplicationsEntitlementsAndRoles()
    {
        await using var context = Fixture.CreateContext();
        var service = CreateService(context);
        var erp = await context.Applications.SingleAsync(application =>
            application.Code == "erp"
        );

        var applications = await service.GetApplicationsAsync();
        var entitlements = await service.GetEntitlementsAsync(erp.Id);
        var roles = await service.GetRolesAsync();

        Assert.Contains(applications, application => application.Code == "erp");
        Assert.NotEmpty(entitlements);
        Assert.Contains(roles, role => role.Name == Roles.Admin);
    }

    private AuthorizationAdminService CreateService(ErpMesDbContext context) =>
        new(context, TimeProvider);
}
