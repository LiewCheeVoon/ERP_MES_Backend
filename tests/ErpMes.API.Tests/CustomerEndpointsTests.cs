using System.Net;
using System.Net.Http.Json;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.Customers.Models;
using ErpMes.Testing;
using ErpMes.Testing.Database;
using Xunit;

namespace ErpMes.API.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class CustomerEndpointsTests(SqlServerFixture fixture) : ApiTestBase(fixture)
{
    [Fact]
    public async Task Anonymous_CannotReadCustomers()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var response = await client.GetAsync("/api/customers");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Viewer_CanReadButCannotWrite()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var login = await LoginAsync(
            client,
            TestOptions.ViewerUserName,
            TestOptions.ViewerPassword
        );
        Authorize(client, login.AccessToken);

        var list = await client.GetAsync("/api/customers");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var create = await client.PostAsJsonAsync(
            "/api/customers",
            new { customerCode = "C-VIEWER", customerName = "Not allowed" }
        );
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);

        var update = await client.PutAsJsonAsync(
            "/api/customers/1",
            new { customerCode = "C-VIEWER", customerName = "Not allowed" }
        );
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);

        var delete = await client.DeleteAsync("/api/customers/1");
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task Admin_CanManageCustomerLifecycle()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var createResponse = await client.PostAsJsonAsync(
            "/api/customers",
            new
            {
                customerCode = "c-9001",
                customerName = "Api Customer",
                industry = "Packaging",
                city = "Shah Alam",
                email = "api@acme.example",
                payTerm = 30,
                payMethod = "GIRO",
                contacts = new[] { new { name = "Alice", position = "Buyer" } },
                branches = new[] { new { name = "HQ", city = "Shah Alam" } },
            }
        );

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);

        var created = await createResponse.Content.ReadFromJsonAsync<CustomerDto>();
        Assert.NotNull(created);
        Assert.Equal("C-9001", created.CustomerCode);
        Assert.Equal("Active", created.Status);
        Assert.Single(created.Contacts);
        Assert.Single(created.Branches);

        var detail = await client.GetFromJsonAsync<CustomerDto>(
            $"/api/customers/{created.Id}"
        );
        Assert.NotNull(detail);
        Assert.Equal("Api Customer", detail.CustomerName);

        var updateResponse = await client.PutAsJsonAsync(
            $"/api/customers/{created.Id}",
            new
            {
                customerCode = "C-9001",
                customerName = "Api Customer Updated",
                contacts = new[]
                {
                    new { id = created.Contacts[0].Id, name = "Alice Updated" },
                },
                branches = Array.Empty<object>(),
            }
        );

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var updated = await updateResponse.Content.ReadFromJsonAsync<CustomerDto>();
        Assert.NotNull(updated);
        Assert.Equal("Api Customer Updated", updated.CustomerName);
        Assert.Equal("Alice Updated", updated.Contacts[0].Name);
        Assert.Empty(updated.Branches);

        var suspendResponse = await client.PostAsync(
            $"/api/customers/{created.Id}/suspend",
            null
        );
        Assert.Equal(HttpStatusCode.OK, suspendResponse.StatusCode);

        var suspended = await suspendResponse.Content.ReadFromJsonAsync<CustomerDto>();
        Assert.NotNull(suspended);
        Assert.Equal("Suspended", suspended.Status);

        var activateResponse = await client.PostAsync(
            $"/api/customers/{created.Id}/activate",
            null
        );
        Assert.Equal(HttpStatusCode.OK, activateResponse.StatusCode);

        var deleteResponse = await client.DeleteAsync($"/api/customers/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var afterDelete = await client.GetAsync($"/api/customers/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task Create_ValidatesRequiredFieldsAndDuplicateCode()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var missingName = await client.PostAsJsonAsync(
            "/api/customers",
            new { customerCode = "C-9101", customerName = " " }
        );
        Assert.Equal(HttpStatusCode.BadRequest, missingName.StatusCode);

        var first = await client.PostAsJsonAsync(
            "/api/customers",
            new { customerCode = "C-9102", customerName = "First" }
        );
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var duplicate = await client.PostAsJsonAsync(
            "/api/customers",
            new { customerCode = "c-9102", customerName = "Second" }
        );
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task List_SupportsSearchPagingAndStatusFilter()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        foreach (var index in new[] { 1, 2, 3 })
        {
            var response = await client.PostAsJsonAsync(
                "/api/customers",
                new
                {
                    customerCode = $"C-92{index:00}",
                    customerName = $"Listed {index}",
                    city = index == 2 ? "Penang" : "Shah Alam",
                }
            );

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        var page = await client.GetFromJsonAsync<PagedResult<CustomerListItemDto>>(
            "/api/customers?page=1&pageSize=2"
        );

        Assert.NotNull(page);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal(2, page.Items.Count);

        var search = await client.GetFromJsonAsync<PagedResult<CustomerListItemDto>>(
            "/api/customers?search=penang"
        );

        Assert.NotNull(search);
        Assert.Single(search.Items);
        Assert.Equal("C-9202", search.Items[0].CustomerCode);

        var created = await client.GetFromJsonAsync<PagedResult<CustomerListItemDto>>(
            "/api/customers?search=C-9201"
        );
        Assert.NotNull(created);

        var suspend = await client.PostAsync(
            $"/api/customers/{created.Items[0].Id}/suspend",
            null
        );
        Assert.Equal(HttpStatusCode.OK, suspend.StatusCode);

        var suspended = await client.GetFromJsonAsync<PagedResult<CustomerListItemDto>>(
            "/api/customers?status=Suspended"
        );

        Assert.NotNull(suspended);
        Assert.Single(suspended.Items);
        Assert.Equal("C-9201", suspended.Items[0].CustomerCode);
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
