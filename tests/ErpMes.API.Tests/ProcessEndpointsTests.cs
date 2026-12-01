using System.Net;
using System.Net.Http.Json;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Mes.Processes.Models;
using ErpMes.Testing;
using ErpMes.Testing.Database;
using Xunit;

namespace ErpMes.API.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class ProcessEndpointsTests(SqlServerFixture fixture) : ApiTestBase(fixture)
{
    [Fact]
    public async Task Anonymous_CannotReadProcesses()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);

        var list = await client.GetAsync("/api/processes");
        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);

        var operators = await client.GetAsync("/api/processes/operators");
        Assert.Equal(HttpStatusCode.Unauthorized, operators.StatusCode);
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

        var list = await client.GetAsync("/api/processes");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var operators = await client.GetFromJsonAsync<List<OperatorDto>>(
            "/api/processes/operators"
        );
        Assert.NotNull(operators);
        Assert.NotEmpty(operators);

        var create = await client.PostAsJsonAsync(
            "/api/processes",
            new { processCode = "PTX", processName = "Not allowed" }
        );
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);

        var update = await client.PutAsJsonAsync(
            "/api/processes/1",
            new { processCode = "PTX", processName = "Not allowed" }
        );
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);

        var delete = await client.DeleteAsync("/api/processes/1");
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task Admin_CanManageProcessLifecycle()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var operators = await client.GetFromJsonAsync<List<OperatorDto>>(
            "/api/processes/operators"
        );
        Assert.NotNull(operators);
        Assert.NotEmpty(operators);
        var operatorId = operators[0].Id;

        var createResponse = await client.PostAsJsonAsync(
            "/api/processes",
            new
            {
                processCode = "ptx",
                processName = "Flexo",
                processDescription = "Printing",
                productionUnits = 100m,
                timeRequiredMin = 15m,
                setupRequired = true,
                settingTimeMin = 10m,
                operatorIds = new[] { operatorId },
            }
        );

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);

        var created = await createResponse.Content.ReadFromJsonAsync<ProcessDto>();
        Assert.NotNull(created);
        Assert.Equal("PTX", created.ProcessCode);
        Assert.Equal("Flexo", created.ProcessName);
        Assert.Equal(100m, created.ProductionUnits);
        Assert.True(created.SetupRequired);
        Assert.Single(created.Operators);
        Assert.Equal(operatorId, created.Operators[0].OperatorId);

        var detail = await client.GetFromJsonAsync<ProcessDto>(
            $"/api/processes/{created.Id}"
        );
        Assert.NotNull(detail);
        Assert.Equal("Printing", detail.ProcessDescription);

        var updateResponse = await client.PutAsJsonAsync(
            $"/api/processes/{created.Id}",
            new
            {
                processCode = "PTX",
                processName = "Flexo Updated",
                productionUnits = 120m,
                timeRequiredMin = 20m,
                setupRequired = false,
                settingTimeMin = 10m,
                operatorIds = Array.Empty<int>(),
            }
        );

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var updated = await updateResponse.Content.ReadFromJsonAsync<ProcessDto>();
        Assert.NotNull(updated);
        Assert.Equal("Flexo Updated", updated.ProcessName);
        Assert.Equal(0m, updated.SettingTimeMin);
        Assert.Empty(updated.Operators);

        var list = await client.GetFromJsonAsync<PagedResult<ProcessListItemDto>>(
            "/api/processes?search=flexo%20updated"
        );
        Assert.NotNull(list);
        Assert.Single(list.Items);
        Assert.Equal("6 units / minute", list.Items[0].PerformanceBenchmark);

        var delete = await client.DeleteAsync($"/api/processes/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var missing = await client.GetAsync($"/api/processes/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task DuplicateCode_ReturnsConflict()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var first = await client.PostAsJsonAsync(
            "/api/processes",
            new { processCode = "PTX", processName = "Flexo" }
        );
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var duplicate = await client.PostAsJsonAsync(
            "/api/processes",
            new { processCode = "ptx", processName = "Flexo 2" }
        );
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task UnknownOperator_ReturnsBadRequest()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory);
        await AuthenticateAsAdminAsync(client);

        var response = await client.PostAsJsonAsync(
            "/api/processes",
            new
            {
                processCode = "PTX",
                processName = "Flexo",
                operatorIds = new[] { 999999 },
            }
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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
