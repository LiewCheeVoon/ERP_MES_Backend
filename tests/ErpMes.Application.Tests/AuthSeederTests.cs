using ErpMes.Application.Authorization;
using ErpMes.Domain.Authorization;
using ErpMes.Infrastructure.Persistence;
using ErpMes.Infrastructure.Persistence.Seed;
using ErpMes.Infrastructure.Security;
using ErpMes.Testing;
using ErpMes.Testing.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ErpMes.Application.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class AuthSeederTests(SqlServerFixture fixture) : DatabaseTestBase(fixture)
{
    [Fact]
    public async Task Seeder_DoesNotRestoreRemovedSeededGrant()
    {
        // Simulate an administrator removing a seeded grant through the admin API (soft delete).
        await using (var adminContext = CreateAuditedContext())
        {
            var viewerRole = await adminContext.Roles.SingleAsync(role =>
                role.NormalizedName == Roles.Viewer.ToUpperInvariant()
            );
            var productsRead = await adminContext.Entitlements.SingleAsync(entitlement =>
                entitlement.Code == Entitlements.ProductsRead
            );

            var grant = await adminContext.RoleEntitlements.SingleAsync(re =>
                re.RoleId == viewerRole.Id && re.EntitlementId == productsRead.Id
            );

            Assert.True(grant.IsSeeded);

            adminContext.RoleEntitlements.Remove(grant);
            await adminContext.SaveChangesAsync();
        }

        await using var seedContext = Fixture.CreateContext();
        await CreateSeeder(seedContext).SeedAsync();

        var viewerRoleId = await seedContext
            .Roles.Where(role => role.NormalizedName == Roles.Viewer.ToUpperInvariant())
            .Select(role => role.Id)
            .SingleAsync();
        var productsReadId = await seedContext
            .Entitlements.Where(entitlement => entitlement.Code == Entitlements.ProductsRead)
            .Select(entitlement => entitlement.Id)
            .SingleAsync();

        var restored = await seedContext.RoleEntitlements.AnyAsync(re =>
            re.RoleId == viewerRoleId && re.EntitlementId == productsReadId
        );

        Assert.False(restored);
    }

    [Fact]
    public async Task Seeder_PreservesNonSeededGrant()
    {
        int viewerRoleId;
        int productsWriteId;

        // An administrator grants an entitlement not present in the seeded role definition.
        await using (var adminContext = CreateAuditedContext())
        {
            var viewerRole = await adminContext.Roles.SingleAsync(role =>
                role.NormalizedName == Roles.Viewer.ToUpperInvariant()
            );
            var productsWrite = await adminContext.Entitlements.SingleAsync(entitlement =>
                entitlement.Code == Entitlements.ProductsWrite
            );

            viewerRoleId = viewerRole.Id;
            productsWriteId = productsWrite.Id;

            adminContext.RoleEntitlements.Add(
                new RoleEntitlement
                {
                    RoleId = viewerRole.Id,
                    EntitlementId = productsWrite.Id,
                }
            );
            await adminContext.SaveChangesAsync();
        }

        await using var seedContext = Fixture.CreateContext();
        await CreateSeeder(seedContext).SeedAsync();

        var grant = await seedContext.RoleEntitlements.SingleAsync(re =>
            re.RoleId == viewerRoleId && re.EntitlementId == productsWriteId
        );

        Assert.False(grant.IsSeeded);
    }

    private static AuthSeeder CreateSeeder(ErpMesDbContext context) =>
        new(
            context,
            new IdentityPasswordHasher(),
            Options.Create(TestOptions.Seed()),
            NullLogger<AuthSeeder>.Instance
        );
}
