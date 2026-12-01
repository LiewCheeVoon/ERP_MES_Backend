using System.Net;
using System.Net.Http.Json;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.Suppliers.Models;
using ErpMes.Testing;
using ErpMes.Testing.Database;
using Xunit;

namespace ErpMes.API.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class SupplierEndpointsTests(SqlServerFixture fixture) : ApiTestBase(fixture)
{
    [Fact]
    public async Task Anonymous_CannotReadSuppliers()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var response = await client.GetAsync("/api/suppliers");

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

        var list = await client.GetAsync("/api/suppliers");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var create = await client.PostAsJsonAsync(
            "/api/suppliers",
            new { supplierCode = "S-VIEWER", supplierName = "Not allowed" }
        );
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);

        var update = await client.PutAsJsonAsync(
            "/api/suppliers/1",
            new { supplierCode = "S-VIEWER", supplierName = "Not allowed" }
        );
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);

        var delete = await client.DeleteAsync("/api/suppliers/1");
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task Admin_CanManageSupplierLifecycle()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var createResponse = await client.PostAsJsonAsync(
            "/api/suppliers",
            new
            {
                supplierCode = "s-9001",
                supplierName = "Api Supplier",
                industry = "Paper",
                city = "Shah Alam",
                state = "Selangor",
                country = "Malaysia",
                email = "api@supplier.example",
                paymentMethod = "BANKADV",
                paymentTerm = 30,
                contacts = new[]
                {
                    new { name = "Alice", position = "Buyer" },
                },
                certifications = new[]
                {
                    new
                    {
                        fscLicenseNo = "FSC-123",
                        certExpiryDate = "2027-06-30",
                    },
                },
                bankAccounts = new[]
                {
                    new
                    {
                        accountNo = "123456",
                        accountName = "Api Supplier",
                        bankName = "Maybank",
                    },
                },
            }
        );

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);

        var created = await createResponse.Content.ReadFromJsonAsync<SupplierDto>();
        Assert.NotNull(created);
        Assert.Equal("S-9001", created.SupplierCode);
        Assert.Equal("Active", created.Status);
        Assert.Single(created.Contacts);
        Assert.Single(created.Certifications);
        Assert.Single(created.BankAccounts);

        var detail = await client.GetFromJsonAsync<SupplierDto>(
            $"/api/suppliers/{created.Id}"
        );
        Assert.NotNull(detail);
        Assert.Equal("Api Supplier", detail.SupplierName);

        var updateResponse = await client.PutAsJsonAsync(
            $"/api/suppliers/{created.Id}",
            new
            {
                supplierCode = "S-9001",
                supplierName = "Api Supplier Updated",
                paymentMethod = "T/T",
                paymentTerm = 45,
                contacts = new[]
                {
                    new { id = created.Contacts[0].Id, name = "Alice Updated" },
                },
                certifications = Array.Empty<object>(),
                bankAccounts = Array.Empty<object>(),
            }
        );

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var updated = await updateResponse.Content.ReadFromJsonAsync<SupplierDto>();
        Assert.NotNull(updated);
        Assert.Equal("Api Supplier Updated", updated.SupplierName);
        Assert.Equal("T/T", updated.PaymentMethod);
        Assert.Equal(45, updated.PaymentTerm);
        Assert.Equal("Alice Updated", updated.Contacts[0].Name);
        Assert.Empty(updated.Certifications);
        Assert.Empty(updated.BankAccounts);

        var suspendResponse = await client.PostAsync(
            $"/api/suppliers/{created.Id}/suspend",
            null
        );
        Assert.Equal(HttpStatusCode.OK, suspendResponse.StatusCode);

        var suspended = await suspendResponse.Content.ReadFromJsonAsync<SupplierDto>();
        Assert.NotNull(suspended);
        Assert.Equal("Suspended", suspended.Status);

        var activateResponse = await client.PostAsync(
            $"/api/suppliers/{created.Id}/activate",
            null
        );
        Assert.Equal(HttpStatusCode.OK, activateResponse.StatusCode);

        var deleteResponse = await client.DeleteAsync($"/api/suppliers/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var afterDelete = await client.GetAsync($"/api/suppliers/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task Create_ValidatesRequiredFieldsAndDuplicateCode()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var missingName = await client.PostAsJsonAsync(
            "/api/suppliers",
            new { supplierCode = "S-9101", supplierName = " " }
        );
        Assert.Equal(HttpStatusCode.BadRequest, missingName.StatusCode);

        var badTerm = await client.PostAsJsonAsync(
            "/api/suppliers",
            new
            {
                supplierCode = "S-9103",
                supplierName = "Bad term",
                paymentTerm = 14,
            }
        );
        Assert.Equal(HttpStatusCode.BadRequest, badTerm.StatusCode);

        var first = await client.PostAsJsonAsync(
            "/api/suppliers",
            new { supplierCode = "S-9102", supplierName = "First" }
        );
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var duplicate = await client.PostAsJsonAsync(
            "/api/suppliers",
            new { supplierCode = "s-9102", supplierName = "Second" }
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
                "/api/suppliers",
                new
                {
                    supplierCode = $"S-92{index:00}",
                    supplierName = $"Listed {index}",
                    city = index == 2 ? "Penang" : "Shah Alam",
                    state = index == 2 ? "Penang" : "Selangor",
                    country = "Malaysia",
                }
            );

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        var page = await client.GetFromJsonAsync<PagedResult<SupplierListItemDto>>(
            "/api/suppliers?page=1&pageSize=2"
        );

        Assert.NotNull(page);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal(2, page.Items.Count);

        var search = await client.GetFromJsonAsync<PagedResult<SupplierListItemDto>>(
            "/api/suppliers?search=penang"
        );

        Assert.NotNull(search);
        Assert.Single(search.Items);
        Assert.Equal("S-9202", search.Items[0].SupplierCode);

        var created = await client.GetFromJsonAsync<PagedResult<SupplierListItemDto>>(
            "/api/suppliers?search=S-9201"
        );
        Assert.NotNull(created);

        var suspend = await client.PostAsync(
            $"/api/suppliers/{created.Items[0].Id}/suspend",
            null
        );
        Assert.Equal(HttpStatusCode.OK, suspend.StatusCode);

        var suspended = await client.GetFromJsonAsync<PagedResult<SupplierListItemDto>>(
            "/api/suppliers?status=Suspended"
        );

        Assert.NotNull(suspended);
        Assert.Single(suspended.Items);
        Assert.Equal("S-9201", suspended.Items[0].SupplierCode);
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
