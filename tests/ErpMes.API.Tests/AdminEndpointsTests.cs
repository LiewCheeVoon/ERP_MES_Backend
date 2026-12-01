using System.Net;
using System.Net.Http.Json;
using ErpMes.Application.Authorization;
using ErpMes.Application.Authorization.Models;
using ErpMes.Testing;
using ErpMes.Testing.Database;
using Xunit;

namespace ErpMes.API.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class AdminEndpointsTests(SqlServerFixture fixture) : ApiTestBase(fixture)
{
    [Fact]
    public async Task Admin_CanListApplicationsEntitlementsAndRoles()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var applications = await client.GetAsync("/api/admin/applications");
        var entitlements = await client.GetAsync("/api/admin/entitlements");
        var roles = await client.GetAsync("/api/admin/roles");

        Assert.Equal(HttpStatusCode.OK, applications.StatusCode);
        Assert.Equal(HttpStatusCode.OK, entitlements.StatusCode);
        Assert.Equal(HttpStatusCode.OK, roles.StatusCode);
    }

    [Fact]
    public async Task CoreEntitlement_CannotBeDeleted()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var entitlements = await client.GetFromJsonAsync<EntitlementDto[]>(
            "/api/admin/entitlements"
        );
        Assert.NotNull(entitlements);

        var manage = entitlements.Single(entitlement =>
            entitlement.Code == Entitlements.ManageEntitlements
        );

        var response = await client.DeleteAsync($"/api/admin/entitlements/{manage.Id}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ApplicationWithEntitlements_CannotBeDeleted()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var applications = await client.GetFromJsonAsync<ApplicationDto[]>(
            "/api/admin/applications"
        );
        Assert.NotNull(applications);

        var erp = applications.Single(application => application.Code == "erp");

        var response = await client.DeleteAsync($"/api/admin/applications/{erp.Id}");
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DuplicateApplication_ReturnsConflict()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var response = await client.PostAsJsonAsync(
            "/api/admin/applications",
            new { code = "erp", name = "Duplicate" }
        );

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private async Task AuthenticateAsAdminAsync(HttpClient client)
    {
        var login = await LoginAsync(
            client,
            TestOptions.AdminUserName,
            TestOptions.AdminPassword
        );

        Authorize(client, login.AccessToken);
    }
}
