using System.Net;
using System.Net.Http.Json;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.Customers.Models;
using ErpMes.Application.Erp.MasterCards.Models;
using ErpMes.Testing;
using ErpMes.Testing.Database;
using Xunit;

namespace ErpMes.API.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class MasterCardEndpointsTests(SqlServerFixture fixture) : ApiTestBase(fixture)
{
    [Fact]
    public async Task Anonymous_CannotReadMasterCards()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var list = await client.GetAsync("/api/customers/1/master-cards");
        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);

        var lookups = await client.GetAsync("/api/master-cards/lookups");
        Assert.Equal(HttpStatusCode.Unauthorized, lookups.StatusCode);
    }

    [Fact]
    public async Task Viewer_CanReadCardsButCannotWriteOrSeePricing()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var login = await LoginAsync(client, TestOptions.ViewerUserName, TestOptions.ViewerPassword);
        Authorize(client, login.AccessToken);

        var list = await client.GetAsync("/api/customers/1/master-cards");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var lookups = await client.GetFromJsonAsync<MasterCardLookupsDto>(
            "/api/master-cards/lookups"
        );
        Assert.NotNull(lookups);
        Assert.NotEmpty(lookups.Uoms);

        var create = await client.PostAsJsonAsync(
            "/api/customers/1/master-cards",
            new { masterCardCode = "MST1", model = "Box" }
        );
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);

        var pricing = await client.GetAsync("/api/master-cards/1/pricing");
        Assert.Equal(HttpStatusCode.Forbidden, pricing.StatusCode);
    }

    [Fact]
    public async Task Admin_CanReadCreatedLookupValues()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var boxTypeResponse = await client.PostAsJsonAsync(
            "/api/master-cards/lookups/box-types",
            new { code = "TSTBOX", name = "Test Box" }
        );

        Assert.Equal(HttpStatusCode.Created, boxTypeResponse.StatusCode);
        Assert.NotNull(boxTypeResponse.Headers.Location);

        var boxType = await client.GetFromJsonAsync<BoxTypeDto>(
            boxTypeResponse.Headers.Location!.ToString()
        );
        Assert.NotNull(boxType);
        Assert.Equal("TSTBOX", boxType.Code);

        var uomResponse = await client.PostAsJsonAsync(
            "/api/master-cards/lookups/uoms",
            new { code = "TSTUOM" }
        );

        Assert.Equal(HttpStatusCode.Created, uomResponse.StatusCode);
        Assert.NotNull(uomResponse.Headers.Location);

        var uom = await client.GetFromJsonAsync<UomDto>(
            uomResponse.Headers.Location!.ToString()
        );
        Assert.NotNull(uom);
        Assert.Equal("TSTUOM", uom.Code);

        var missing = await client.GetAsync("/api/master-cards/lookups/box-types/999999");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Admin_CanManageMasterCardLifecycle()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var customerId = await CreateCustomerAsync(client, "C-9001", "Test Customer");

        var lookups = await client.GetFromJsonAsync<MasterCardLookupsDto>(
            "/api/master-cards/lookups"
        );
        Assert.NotNull(lookups);
        var boxTypeId = lookups.BoxTypes[0].Id;

        var createResponse = await client.PostAsJsonAsync(
            $"/api/customers/{customerId}/master-cards",
            new
            {
                masterCardCode = "mst10001",
                model = "COMPACT BRAKE FLUID",
                partCode = "PWPCT02031",
                boxTypeId,
                length = 396m,
                width = 308m,
                height = 187m,
                numberOfPrintingColor = 2,
                processIds = Array.Empty<int>(),
            }
        );

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);

        var created = await createResponse.Content.ReadFromJsonAsync<MasterCardDto>();
        Assert.NotNull(created);
        Assert.Equal("MST10001", created.MasterCardCode);
        Assert.Equal(1, created.LatestVersion);
        Assert.Equal("COMPACT BRAKE FLUID", created.LatestRevision.Model);
        Assert.Equal(396m, created.LatestRevision.Length);
        Assert.Equal(boxTypeId, created.LatestRevision.BoxTypeId);
        Assert.NotNull(created.LatestRevision.ConcurrencyStamp);

        var updateResponse = await client.PutAsJsonAsync(
            $"/api/master-cards/{created.Id}",
            new
            {
                model = "COMPACT BRAKE FLUID DOT 3",
                concurrencyStamp = created.LatestRevision.ConcurrencyStamp,
                isActive = false,
                processIds = Array.Empty<int>(),
            }
        );

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var updated = await updateResponse.Content.ReadFromJsonAsync<MasterCardDto>();
        Assert.NotNull(updated);
        Assert.False(updated.IsActive);
        Assert.Equal("COMPACT BRAKE FLUID DOT 3", updated.LatestRevision.Model);

        var revisionResponse = await client.PostAsync(
            $"/api/master-cards/{created.Id}/revisions",
            null
        );

        Assert.Equal(HttpStatusCode.Created, revisionResponse.StatusCode);

        var revision = await revisionResponse.Content.ReadFromJsonAsync<MasterCardRevisionDto>();
        Assert.NotNull(revision);
        Assert.Equal(2, revision.Version);

        var pricingResponse = await client.PutAsJsonAsync(
            $"/api/master-cards/{created.Id}/pricing",
            new
            {
                prices = new[]
                {
                    new
                    {
                        packageCode = "PKG-A",
                        quantity = 1m,
                        packagePrice = 4.5m,
                        remarks = "Initial",
                    },
                },
            }
        );

        Assert.Equal(HttpStatusCode.OK, pricingResponse.StatusCode);

        var prices = await pricingResponse.Content.ReadFromJsonAsync<List<MasterCardPriceDto>>();
        Assert.NotNull(prices);
        Assert.Single(prices);
        Assert.Equal("PKG-A", prices[0].PackageCode);

        var history = await client.GetFromJsonAsync<List<MasterCardPriceHistoryDto>>(
            $"/api/master-cards/{created.Id}/pricing/history"
        );
        Assert.NotNull(history);
        Assert.Contains(history, item => item.ChangeType == "Created");

        var delete = await client.DeleteAsync($"/api/master-cards/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var missing = await client.GetAsync($"/api/master-cards/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task DuplicateMasterCardCode_ReturnsConflict()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var customerId = await CreateCustomerAsync(client, "C-9002", "Second Customer");

        var first = await client.PostAsJsonAsync(
            $"/api/customers/{customerId}/master-cards",
            new { masterCardCode = "MST10001", model = "Box" }
        );
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var duplicate = await client.PostAsJsonAsync(
            $"/api/customers/{customerId}/master-cards",
            new { masterCardCode = "mst10001", model = "Box 2" }
        );
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task StaleUpdate_ReturnsConflict()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var customerId = await CreateCustomerAsync(client, "C-9003", "Third Customer");

        var createResponse = await client.PostAsJsonAsync(
            $"/api/customers/{customerId}/master-cards",
            new { masterCardCode = "MST10001", model = "Box" }
        );
        var created = await createResponse.Content.ReadFromJsonAsync<MasterCardDto>();
        Assert.NotNull(created);

        var stale = created.LatestRevision.ConcurrencyStamp;

        var firstUpdate = await client.PutAsJsonAsync(
            $"/api/master-cards/{created.Id}",
            new { model = "Box v2", concurrencyStamp = stale }
        );
        Assert.Equal(HttpStatusCode.OK, firstUpdate.StatusCode);

        var staleUpdate = await client.PutAsJsonAsync(
            $"/api/master-cards/{created.Id}",
            new { model = "Box v3", concurrencyStamp = stale }
        );
        Assert.Equal(HttpStatusCode.Conflict, staleUpdate.StatusCode);
    }

    private async Task AuthenticateAsAdminAsync(HttpClient client)
    {
        var login = await LoginAsync(client, TestOptions.AdminUserName, TestOptions.AdminPassword);
        Authorize(client, login.AccessToken);
    }

    private static async Task<int> CreateCustomerAsync(
        HttpClient client,
        string code,
        string name
    )
    {
        var response = await client.PostAsJsonAsync(
            "/api/customers",
            new { customerCode = code, customerName = name }
        );
        response.EnsureSuccessStatusCode();

        var created = await response.Content.ReadFromJsonAsync<CustomerDto>();

        return created?.Id ?? throw new InvalidOperationException("Customer was not created.");
    }
}
