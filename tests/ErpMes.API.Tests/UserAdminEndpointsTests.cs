using System.Net;
using System.Net.Http.Json;
using ErpMes.Application.Authorization.Models;
using ErpMes.Application.Common.Models;
using ErpMes.Testing;
using ErpMes.Testing.Database;
using Xunit;

namespace ErpMes.API.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class UserAdminEndpointsTests(SqlServerFixture fixture) : ApiTestBase(fixture)
{
    [Fact]
    public async Task Admin_CanCreateListAndGetUser()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var roles = await client.GetFromJsonAsync<RoleDto[]>("/api/admin/roles");
        Assert.NotNull(roles);
        var viewerRoleId = roles.Single(role => role.Name == "Viewer").Id;

        var create = await client.PostAsJsonAsync(
            "/api/admin/users",
            new
            {
                userName = "jdoe",
                displayName = "Jane Doe",
                shortName = "JD",
                email = "jane@example.com",
                initialPassword = "ChangeMe!123",
                roleIds = new[] { viewerRoleId },
            }
        );
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        var created = await create.Content.ReadFromJsonAsync<UserDetailDto>();
        Assert.NotNull(created);
        Assert.True(created.MustChangePassword);
        Assert.Contains(created.Roles, role => role.Name == "Viewer");

        var list = await client.GetFromJsonAsync<PagedResult<UserListItemDto>>(
            "/api/admin/users?search=jdoe"
        );
        Assert.NotNull(list);
        Assert.Equal(1, list.TotalCount);
        Assert.Equal("jdoe", list.Items[0].UserName);

        var detail = await client.GetFromJsonAsync<UserDetailDto>($"/api/admin/users/{created.Id}");
        Assert.NotNull(detail);
        Assert.Equal("JD", detail.ShortName);
        Assert.NotEmpty(detail.EffectiveAccess);
    }

    [Fact]
    public async Task Viewer_CannotAccessUserAdmin()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var login = await LoginAsync(client, TestOptions.ViewerUserName, TestOptions.ViewerPassword);
        Authorize(client, login.AccessToken);

        var response = await client.GetAsync("/api/admin/users");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var audit = await client.GetAsync("/api/admin/audit");
        Assert.Equal(HttpStatusCode.Forbidden, audit.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_ClearsMustChangePasswordFlag()
    {
        using var factory = CreateFactory();
        using var adminClient = CreateClient(factory);
        await AuthenticateAsAdminAsync(adminClient);

        var create = await adminClient.PostAsJsonAsync(
            "/api/admin/users",
            new
            {
                userName = "jdoe",
                displayName = "Jane Doe",
                initialPassword = "Initial!123",
                roleIds = Array.Empty<int>(),
            }
        );
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        using var userClient = CreateClient(factory);
        var firstLogin = await LoginAsync(userClient, "jdoe", "Initial!123");
        Assert.True(firstLogin.User.MustChangePassword);

        Authorize(userClient, firstLogin.AccessToken);

        var change = await userClient.PostAsJsonAsync(
            "/api/auth/change-password",
            new { currentPassword = "Initial!123", newPassword = "NewPass!123" }
        );
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);

        using var secondClient = CreateClient(factory);
        var secondLogin = await LoginAsync(secondClient, "jdoe", "NewPass!123");
        Assert.False(secondLogin.User.MustChangePassword);
    }

    [Fact]
    public async Task AuditTrail_RecordsUserCreation()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        await client.PostAsJsonAsync(
            "/api/admin/users",
            new
            {
                userName = "jdoe",
                displayName = "Jane Doe",
                initialPassword = "ChangeMe!123",
                roleIds = Array.Empty<int>(),
            }
        );

        var audit = await client.GetFromJsonAsync<PagedResult<AuditEntryDto>>(
            "/api/admin/audit?action=user.created"
        );
        Assert.NotNull(audit);
        Assert.Contains(audit.Items, entry => entry.TargetKey == "jdoe");
    }

    private async Task AuthenticateAsAdminAsync(HttpClient client)
    {
        var login = await LoginAsync(client, TestOptions.AdminUserName, TestOptions.AdminPassword);
        Authorize(client, login.AccessToken);
    }
}
