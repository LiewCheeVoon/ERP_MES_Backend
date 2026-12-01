using ErpMes.Application.Common.Exceptions;
using ErpMes.Application.Mes.Processes;
using ErpMes.Application.Mes.Processes.Models;
using ErpMes.Domain.Mes.Processes;
using ErpMes.Infrastructure.Persistence;
using ErpMes.Testing.Database;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ErpMes.Application.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class ProcessServiceTests(SqlServerFixture fixture) : DatabaseTestBase(fixture)
{
    [Fact]
    public async Task CreateProcess_PersistsFieldsAndOperatorOrder()
    {
        await using var context = CreateAuditedContext();
        var first = await AddOperatorAsync(context, "OP-101", "Ahmad");
        var second = await AddOperatorAsync(context, "OP-102", "Lim");
        var service = new ProcessService(context);

        var created = await service.CreateProcessAsync(
            new CreateProcessRequest
            {
                ProcessCode = " ptx ",
                ProcessName = " Flexo ",
                ProcessDescription = " Printing ",
                ProductionUnits = 100m,
                TimeRequiredMin = 15m,
                SetupRequired = false,
                SettingTimeMin = 5m,
                OperatorIds = [second.Id, first.Id],
            }
        );

        Assert.Equal("PTX", created.ProcessCode);
        Assert.Equal("Flexo", created.ProcessName);
        Assert.Equal("Printing", created.ProcessDescription);
        Assert.Equal(100m, created.ProductionUnits);
        Assert.Equal(15m, created.TimeRequiredMin);
        Assert.False(created.SetupRequired);
        Assert.Equal(0m, created.SettingTimeMin);
        Assert.Equal(DateOnly.FromDateTime(InitialTime.UtcDateTime), created.CreatedDate);
        Assert.Equal(
            new[] { second.Id, first.Id },
            created.Operators.Select(item => item.OperatorId).ToArray()
        );
        Assert.Equal(
            new[] { "OP-102", "OP-101" },
            created.Operators.Select(item => item.OperatorCode).ToArray()
        );
    }

    [Fact]
    public async Task CreateProcess_RequiresCodeAndName()
    {
        await using var context = CreateAuditedContext();
        var service = new ProcessService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateProcessAsync(
                new CreateProcessRequest { ProcessCode = " ", ProcessName = "Flexo" }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateProcessAsync(
                new CreateProcessRequest { ProcessCode = "PTX", ProcessName = "  " }
            )
        );
    }

    [Fact]
    public async Task CreateProcess_ValidatesCodeFormat()
    {
        await using var context = CreateAuditedContext();
        var service = new ProcessService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateProcessAsync(
                new CreateProcessRequest { ProcessCode = "P T X", ProcessName = "Flexo" }
            )
        );
    }

    [Fact]
    public async Task CreateProcess_RejectsNegativeMeasurements()
    {
        await using var context = CreateAuditedContext();
        var service = new ProcessService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateProcessAsync(
                new CreateProcessRequest
                {
                    ProcessCode = "PTX",
                    ProcessName = "Flexo",
                    ProductionUnits = -1m,
                }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateProcessAsync(
                new CreateProcessRequest
                {
                    ProcessCode = "SL",
                    ProcessName = "Slitting",
                    TimeRequiredMin = -1m,
                }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateProcessAsync(
                new CreateProcessRequest
                {
                    ProcessCode = "DC",
                    ProcessName = "Die-Cutting",
                    SetupRequired = true,
                    SettingTimeMin = -1m,
                }
            )
        );
    }

    [Fact]
    public async Task CreateProcess_RejectsDuplicateCode()
    {
        await using var context = CreateAuditedContext();
        var service = new ProcessService(context);

        await service.CreateProcessAsync(
            new CreateProcessRequest { ProcessCode = "PTX", ProcessName = "Flexo" }
        );

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateProcessAsync(
                new CreateProcessRequest { ProcessCode = "ptx", ProcessName = "Flexo 2" }
            )
        );
    }

    [Fact]
    public async Task CreateProcess_RejectsUnknownOperator()
    {
        await using var context = CreateAuditedContext();
        var service = new ProcessService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateProcessAsync(
                new CreateProcessRequest
                {
                    ProcessCode = "PTX",
                    ProcessName = "Flexo",
                    OperatorIds = [999],
                }
            )
        );
    }

    [Fact]
    public async Task CreateProcess_RejectsDuplicateOperatorIds()
    {
        await using var context = CreateAuditedContext();
        var item = await AddOperatorAsync(context, "OP-101");
        var service = new ProcessService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateProcessAsync(
                new CreateProcessRequest
                {
                    ProcessCode = "PTX",
                    ProcessName = "Flexo",
                    OperatorIds = [item.Id, item.Id],
                }
            )
        );
    }

    [Fact]
    public async Task CreateProcess_RejectsInactiveOperator()
    {
        await using var context = CreateAuditedContext();
        var item = await AddOperatorAsync(context, "OP-101", isActive: false);
        var service = new ProcessService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateProcessAsync(
                new CreateProcessRequest
                {
                    ProcessCode = "PTX",
                    ProcessName = "Flexo",
                    OperatorIds = [item.Id],
                }
            )
        );
    }

    [Fact]
    public async Task UpdateProcess_ReplacesAndReordersOperators()
    {
        await using var context = CreateAuditedContext();
        var first = await AddOperatorAsync(context, "OP-101");
        var second = await AddOperatorAsync(context, "OP-102");
        var third = await AddOperatorAsync(context, "OP-103");
        var service = new ProcessService(context);

        var created = await service.CreateProcessAsync(
            new CreateProcessRequest
            {
                ProcessCode = "PTX",
                ProcessName = "Flexo",
                OperatorIds = [first.Id, second.Id],
            }
        );

        var updated = await service.UpdateProcessAsync(
            created.Id,
            new UpdateProcessRequest
            {
                ProcessCode = "PTX",
                ProcessName = "Flexo Updated",
                OperatorIds = [third.Id, first.Id],
            }
        );

        Assert.Equal("Flexo Updated", updated.ProcessName);
        Assert.Equal(
            new[] { third.Id, first.Id },
            updated.Operators.Select(item => item.OperatorId).ToArray()
        );

        var removed = await context
            .ProcessOperators.IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(item => item.ProcessId == created.Id && item.OperatorId == second.Id);

        Assert.True(removed.IsDeleted);
    }

    [Fact]
    public async Task UpdateProcess_RejectsDuplicateCode()
    {
        await using var context = CreateAuditedContext();
        var service = new ProcessService(context);

        await service.CreateProcessAsync(
            new CreateProcessRequest { ProcessCode = "PTX", ProcessName = "Flexo" }
        );
        var second = await service.CreateProcessAsync(
            new CreateProcessRequest { ProcessCode = "SL", ProcessName = "Slitting" }
        );

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.UpdateProcessAsync(
                second.Id,
                new UpdateProcessRequest { ProcessCode = "PTX", ProcessName = "Slitting" }
            )
        );
    }

    [Fact]
    public async Task DeleteProcess_SoftDeletesProcessAndAssignments_AndFreesCode()
    {
        await using var context = CreateAuditedContext();
        var item = await AddOperatorAsync(context, "OP-101");
        var service = new ProcessService(context);

        var created = await service.CreateProcessAsync(
            new CreateProcessRequest
            {
                ProcessCode = "PTX",
                ProcessName = "Flexo",
                OperatorIds = [item.Id],
            }
        );

        await service.DeleteProcessAsync(created.Id);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetProcessAsync(created.Id));

        var deletedProcess = await context
            .Processes.IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(process => process.Id == created.Id);

        Assert.True(deletedProcess.IsDeleted);

        var assignments = await context
            .ProcessOperators.IgnoreQueryFilters()
            .AsNoTracking()
            .Where(assignment => assignment.ProcessId == created.Id)
            .ToListAsync();

        Assert.All(assignments, assignment => Assert.True(assignment.IsDeleted));

        var recreated = await service.CreateProcessAsync(
            new CreateProcessRequest { ProcessCode = "PTX", ProcessName = "Flexo again" }
        );

        Assert.Equal("PTX", recreated.ProcessCode);
    }

    [Fact]
    public async Task GetProcess_ReturnsNotFound()
    {
        await using var context = CreateAuditedContext();
        var service = new ProcessService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetProcessAsync(12345));
    }

    [Fact]
    public async Task GetProcesses_PagesSearchesOrdersAndComputesBenchmark()
    {
        await using var context = CreateAuditedContext();
        var service = new ProcessService(context);

        await service.CreateProcessAsync(
            new CreateProcessRequest
            {
                ProcessCode = "PTX",
                ProcessName = "Flexo",
                ProcessDescription = "Printing",
                ProductionUnits = 100m,
                TimeRequiredMin = 15m,
            }
        );
        await service.CreateProcessAsync(
            new CreateProcessRequest
            {
                ProcessCode = "SL",
                ProcessName = "Slitting",
                ProductionUnits = 80m,
                TimeRequiredMin = 10m,
            }
        );
        await service.CreateProcessAsync(
            new CreateProcessRequest
            {
                ProcessCode = "AG",
                ProcessName = "Auto Gluing",
                ProductionUnits = 90m,
                TimeRequiredMin = 0m,
            }
        );

        var page = await service.GetProcessesAsync(
            new ProcessListRequest { Page = 1, PageSize = 2 }
        );

        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.Items.Count);
        Assert.Equal(new[] { "AG", "PTX" }, page.Items.Select(item => item.ProcessCode).ToArray());
        Assert.Null(page.Items.Single(item => item.ProcessCode == "AG").PerformanceBenchmark);
        Assert.Equal(
            "6.67 units / minute",
            page.Items.Single(item => item.ProcessCode == "PTX").PerformanceBenchmark
        );

        var search = await service.GetProcessesAsync(new ProcessListRequest { Search = "print" });

        Assert.Single(search.Items);
        Assert.Equal("PTX", search.Items[0].ProcessCode);
    }

    [Fact]
    public async Task GetOperators_ReturnsActiveOperatorsInCodeOrder()
    {
        await using var context = CreateAuditedContext();
        await AddOperatorAsync(context, "OP-102", "Second");
        await AddOperatorAsync(context, "OP-101", "First");
        await AddOperatorAsync(context, "OP-103", "Inactive", isActive: false);

        var service = new ProcessService(context);
        var operators = await service.GetOperatorsAsync();
        var codes = operators.Select(item => item.OperatorCode).ToArray();

        Assert.Contains("OP-101", codes);
        Assert.Contains("OP-102", codes);
        Assert.DoesNotContain("OP-103", codes);
        Assert.All(operators, item => Assert.True(item.IsActive));
        Assert.Equal(codes.OrderBy(code => code, StringComparer.Ordinal), codes);
    }

    private static async Task<Operator> AddOperatorAsync(
        ErpMesDbContext context,
        string code,
        string? name = null,
        bool isActive = true
    )
    {
        var item = new Operator
        {
            OperatorCode = code,
            OperatorName = name ?? code,
            IsActive = isActive,
        };

        context.Operators.Add(item);
        await context.SaveChangesAsync();

        return item;
    }
}
