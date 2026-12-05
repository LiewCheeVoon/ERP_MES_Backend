using ErpMes.Application.Common.Exceptions;
using ErpMes.Application.Erp.MasterCards;
using ErpMes.Application.Erp.MasterCards.Models;
using ErpMes.Domain.Erp.Customers;
using ErpMes.Domain.Erp.MasterCards;
using ErpMes.Domain.Mes.Processes;
using ErpMes.Infrastructure.Persistence;
using ErpMes.Testing.Database;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using Xunit;

namespace ErpMes.Application.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class MasterCardServiceTests(SqlServerFixture fixture) : DatabaseTestBase(fixture)
{
    [Fact]
    public async Task CreateMasterCard_PersistsSpecAndOrderedSteps()
    {
        await using var context = CreateAuditedContext();
        var customer = await AddCustomerAsync(context, "C-1001", "Gatta Packaging");
        var first = await AddProcessAsync(context, "PTX", "Flexo");
        var second = await AddProcessAsync(context, "SL", "Slitting");
        var boxType = await FirstBoxTypeAsync(context);
        var service = new MasterCardService(context);

        var created = await service.CreateMasterCardAsync(
            customer.Id,
            new CreateMasterCardRequest
            {
                MasterCardCode = " mst10001 ",
                Model = " COMPACT BRAKE FLUID ",
                PartCode = " PWPCT02031 ",
                BoxTypeId = boxType.Id,
                Length = 396m,
                Width = 308m,
                Height = 187m,
                NumberOfPrintingColor = 2,
                JointType = "glued",
                ProcessIds = [second.Id, first.Id],
            }
        );

        Assert.Equal("MST10001", created.MasterCardCode);
        Assert.Equal(1, created.LatestVersion);
        Assert.Equal(customer.Id, created.CustomerId);
        Assert.True(created.IsActive);

        var revision = created.LatestRevision;
        Assert.Equal("COMPACT BRAKE FLUID", revision.Model);
        Assert.Equal("PWPCT02031", revision.PartCode);
        Assert.Equal(boxType.Id, revision.BoxTypeId);
        Assert.Equal("Glued", revision.JointType);
        Assert.Equal(396m, revision.Length);
        Assert.Equal(2, revision.NumberOfPrintingColor);
        Assert.Equal(
            new[] { second.Id, first.Id },
            revision.Steps.Select(item => item.ProcessId).ToArray()
        );
        Assert.Equal(
            new[] { "SL", "PTX" },
            revision.Steps.Select(item => item.ProcessCode).ToArray()
        );
        Assert.Equal(DateOnly.FromDateTime(InitialTime.UtcDateTime), revision.EntryDate);
        Assert.NotNull(revision.ConcurrencyStamp);
    }

    [Fact]
    public async Task CreateMasterCard_RequiresModelAndValidCode()
    {
        await using var context = CreateAuditedContext();
        var customer = await AddCustomerAsync(context, "C-1001");
        var service = new MasterCardService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateMasterCardAsync(
                customer.Id,
                new CreateMasterCardRequest { MasterCardCode = "MST1", Model = " " }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateMasterCardAsync(
                customer.Id,
                new CreateMasterCardRequest { MasterCardCode = "MST 1", Model = "Box" }
            )
        );
    }

    [Fact]
    public async Task CreateMasterCard_RejectsDuplicateCodeGlobally()
    {
        await using var context = CreateAuditedContext();
        var firstCustomer = await AddCustomerAsync(context, "C-1001");
        var secondCustomer = await AddCustomerAsync(context, "C-1002");
        var service = new MasterCardService(context);

        await service.CreateMasterCardAsync(
            firstCustomer.Id,
            new CreateMasterCardRequest { MasterCardCode = "MST10001", Model = "Box" }
        );

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateMasterCardAsync(
                secondCustomer.Id,
                new CreateMasterCardRequest { MasterCardCode = "mst10001", Model = "Box" }
            )
        );
    }

    [Fact]
    public async Task CreateMasterCard_RejectsUnknownAndDuplicateProcesses()
    {
        await using var context = CreateAuditedContext();
        var customer = await AddCustomerAsync(context, "C-1001");
        var process = await AddProcessAsync(context, "PTX", "Flexo");
        var service = new MasterCardService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateMasterCardAsync(
                customer.Id,
                new CreateMasterCardRequest
                {
                    MasterCardCode = "MST1",
                    Model = "Box",
                    ProcessIds = [999999],
                }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateMasterCardAsync(
                customer.Id,
                new CreateMasterCardRequest
                {
                    MasterCardCode = "MST2",
                    Model = "Box",
                    ProcessIds = [process.Id, process.Id],
                }
            )
        );
    }

    [Fact]
    public async Task UpdateMasterCard_ReplacesAndReordersSteps()
    {
        await using var context = CreateAuditedContext();
        var customer = await AddCustomerAsync(context, "C-1001");
        var first = await AddProcessAsync(context, "PTX", "Flexo");
        var second = await AddProcessAsync(context, "SL", "Slitting");
        var third = await AddProcessAsync(context, "DC", "Die-Cutting");
        var service = new MasterCardService(context);

        var created = await service.CreateMasterCardAsync(
            customer.Id,
            new CreateMasterCardRequest
            {
                MasterCardCode = "MST10001",
                Model = "Box",
                ProcessIds = [first.Id, second.Id],
            }
        );

        var updated = await service.UpdateMasterCardAsync(
            created.Id,
            new UpdateMasterCardRequest
            {
                Model = "Box Updated",
                IsActive = false,
                ConcurrencyStamp = created.LatestRevision.ConcurrencyStamp,
                ProcessIds = [third.Id, first.Id],
            }
        );

        Assert.False(updated.IsActive);
        Assert.Equal("Box Updated", updated.LatestRevision.Model);
        Assert.Equal(
            new[] { third.Id, first.Id },
            updated.LatestRevision.Steps.Select(item => item.ProcessId).ToArray()
        );

        var removed = await context
            .MasterCardProcessSteps.IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(item => item.RevisionId == created.LatestRevision.Id && item.ProcessId == second.Id);

        Assert.True(removed.IsDeleted);
    }

    [Fact]
    public async Task UpdateMasterCard_RejectsStaleConcurrencyStamp()
    {
        await using var context = CreateAuditedContext();
        var customer = await AddCustomerAsync(context, "C-1001");
        var service = new MasterCardService(context);

        var created = await service.CreateMasterCardAsync(
            customer.Id,
            new CreateMasterCardRequest { MasterCardCode = "MST10001", Model = "Box" }
        );

        var stale = created.LatestRevision.ConcurrencyStamp;

        var firstUpdate = await service.UpdateMasterCardAsync(
            created.Id,
            new UpdateMasterCardRequest
            {
                Model = "Box v2",
                ConcurrencyStamp = created.LatestRevision.ConcurrencyStamp,
            }
        );

        Assert.NotEqual(stale, firstUpdate.LatestRevision.ConcurrencyStamp);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.UpdateMasterCardAsync(
                created.Id,
                new UpdateMasterCardRequest { Model = "Box v3", ConcurrencyStamp = stale }
            )
        );
    }

    [Fact]
    public async Task CreateRevision_CopiesSpecAndStepsAndIncrementsVersion()
    {
        await using var context = CreateAuditedContext();
        var customer = await AddCustomerAsync(context, "C-1001");
        var first = await AddProcessAsync(context, "PTX", "Flexo");
        var service = new MasterCardService(context);

        var created = await service.CreateMasterCardAsync(
            customer.Id,
            new CreateMasterCardRequest
            {
                MasterCardCode = "MST10001",
                Model = "Box",
                Length = 100m,
                Colour1 = "BLACK",
                ProcessIds = [first.Id],
            }
        );

        var revision = await service.CreateRevisionAsync(created.Id);

        Assert.Equal(2, revision.Version);
        Assert.Equal("Box", revision.Model);
        Assert.Equal(100m, revision.Length);
        Assert.Equal("BLACK", revision.Colour1);
        Assert.Single(revision.Steps);
        Assert.Equal(first.Id, revision.Steps[0].ProcessId);

        var card = await service.GetMasterCardAsync(created.Id);
        Assert.Equal(2, card.LatestVersion);
        Assert.Equal(2, card.Revisions.Count);
    }

    [Fact]
    public async Task DeleteMasterCard_SoftDeletesCardAndFreesCode()
    {
        await using var context = CreateAuditedContext();
        var customer = await AddCustomerAsync(context, "C-1001");
        var process = await AddProcessAsync(context, "PTX", "Flexo");
        var service = new MasterCardService(context);

        var created = await service.CreateMasterCardAsync(
            customer.Id,
            new CreateMasterCardRequest
            {
                MasterCardCode = "MST10001",
                Model = "Box",
                ProcessIds = [process.Id],
            }
        );

        await service.DeleteMasterCardAsync(created.Id);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetMasterCardAsync(created.Id));

        var deleted = await context
            .MasterCards.IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(item => item.Id == created.Id);

        Assert.True(deleted.IsDeleted);

        var recreated = await service.CreateMasterCardAsync(
            customer.Id,
            new CreateMasterCardRequest { MasterCardCode = "MST10001", Model = "Box again" }
        );

        Assert.Equal("MST10001", recreated.MasterCardCode);
    }

    [Fact]
    public async Task GetMasterCards_SearchesAndPages()
    {
        await using var context = CreateAuditedContext();
        var customer = await AddCustomerAsync(context, "C-1001");
        var otherCustomer = await AddCustomerAsync(context, "C-1002");
        var service = new MasterCardService(context);

        await service.CreateMasterCardAsync(
            customer.Id,
            new CreateMasterCardRequest { MasterCardCode = "MST10001", Model = "Brake Fluid" }
        );
        await service.CreateMasterCardAsync(
            customer.Id,
            new CreateMasterCardRequest { MasterCardCode = "MST10002", Model = "Bottom Tray" }
        );
        await service.CreateMasterCardAsync(
            otherCustomer.Id,
            new CreateMasterCardRequest { MasterCardCode = "MST20001", Model = "Other Box" }
        );

        var page = await service.GetMasterCardsAsync(
            customer.Id,
            new MasterCardListRequest { Page = 1, PageSize = 1 }
        );

        Assert.Equal(2, page.TotalCount);
        Assert.Single(page.Items);

        var search = await service.GetMasterCardsAsync(
            customer.Id,
            new MasterCardListRequest { Search = "tray" }
        );

        Assert.Single(search.Items);
        Assert.Equal("MST10002", search.Items[0].MasterCardCode);
    }

    [Fact]
    public async Task UpdatePrices_WritesHistoryAndEnforcesUniquePair()
    {
        await using var context = CreateAuditedContext();
        var customer = await AddCustomerAsync(context, "C-1001");
        var service = new MasterCardService(context);

        var created = await service.CreateMasterCardAsync(
            customer.Id,
            new CreateMasterCardRequest { MasterCardCode = "MST10001", Model = "Box" }
        );

        var added = await service.UpdatePricesAsync(
            created.Id,
            new UpdatePricesRequest
            {
                Prices =
                [
                    new MasterCardPriceRequest
                    {
                        PackageCode = "pkg-a",
                        Quantity = 1m,
                        PackagePrice = 4.5m,
                        Remarks = "Initial",
                    },
                ],
            }
        );

        var price = Assert.Single(added);
        Assert.Equal("PKG-A", price.PackageCode);
        Assert.Equal(4.5m, price.PackagePrice);
        Assert.Equal("MYR", price.CurrencyCode);

        var updated = await service.UpdatePricesAsync(
            created.Id,
            new UpdatePricesRequest
            {
                Prices =
                [
                    new MasterCardPriceRequest
                    {
                        Id = price.Id,
                        PackageCode = "PKG-A",
                        Quantity = 1m,
                        PackagePrice = 3.5m,
                        Remarks = "Reduced",
                    },
                ],
            }
        );

        Assert.Equal(3.5m, Assert.Single(updated).PackagePrice);

        var history = await service.GetPriceHistoryAsync(created.Id);

        Assert.Contains(history, item => item.ChangeType == "Created" && item.PackagePrice == 4.5m);
        Assert.Contains(history, item => item.ChangeType == "Updated" && item.PackagePrice == 4.5m);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.UpdatePricesAsync(
                created.Id,
                new UpdatePricesRequest
                {
                    Prices = [new MasterCardPriceRequest { PackageCode = "PKG-A", Quantity = 1m, PackagePrice = 2m }],
                }
            )
        );
    }

    [Fact]
    public async Task GetLookups_ReturnsSeededBoxTypesAndUoms()
    {
        await using var context = CreateAuditedContext();
        var service = new MasterCardService(context);

        var lookups = await service.GetLookupsAsync();

        Assert.Contains(lookups.BoxTypes, item => item.Code == "CTN");
        Assert.Contains(lookups.Uoms, item => item.Code == "MM");
    }

    [Fact]
    public async Task GetMasterCards_PagesStableWhenSortKeyTies()
    {
        await using var context = CreateAuditedContext();
        var customer = await AddCustomerAsync(context, "C-1001");
        var service = new MasterCardService(context);

        foreach (var code in new[] { "MST10001", "MST10002", "MST10003" })
        {
            await service.CreateMasterCardAsync(
                customer.Id,
                new CreateMasterCardRequest { MasterCardCode = code, Model = "Same Model" }
            );
        }

        var first = await service.GetMasterCardsAsync(
            customer.Id,
            new MasterCardListRequest { SortBy = "model", Page = 1, PageSize = 2 }
        );
        var second = await service.GetMasterCardsAsync(
            customer.Id,
            new MasterCardListRequest { SortBy = "model", Page = 2, PageSize = 2 }
        );

        var ids = first.Items.Concat(second.Items).Select(item => item.Id).ToList();

        Assert.Equal(3, ids.Count);
        Assert.Equal(3, ids.Distinct().Count());
    }

    [Fact]
    public async Task LookupById_ReturnsValueAndThrowsWhenMissing()
    {
        await using var context = CreateAuditedContext();
        var service = new MasterCardService(context);
        var lookups = await service.GetLookupsAsync();

        var boxType = lookups.BoxTypes[0];
        var uom = lookups.Uoms[0];

        Assert.Equal(boxType, await service.GetBoxTypeAsync(boxType.Id));
        Assert.Equal(uom, await service.GetUomAsync(uom.Id));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.GetBoxTypeAsync(int.MaxValue)
        );
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetUomAsync(int.MaxValue));
    }

    [Fact]
    public async Task SetArtwork_RejectsNonLatestRevision()
    {
        await using var context = CreateAuditedContext();
        var customer = await AddCustomerAsync(context, "C-1001");
        var service = new MasterCardService(context);

        var created = await service.CreateMasterCardAsync(
            customer.Id,
            new CreateMasterCardRequest { MasterCardCode = "MST10001", Model = "Box" }
        );

        await service.CreateRevisionAsync(created.Id);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.SetArtworkAsync(
                created.Id,
                1,
                "art.png",
                "image/png",
                new MemoryStream(CreatePng())
            )
        );
    }

    [Fact]
    public async Task Export_ProducesPdfIncludingArtwork()
    {
        await using var context = CreateAuditedContext();
        var customer = await AddCustomerAsync(context, "C-1001");
        var service = new MasterCardService(context);

        var created = await service.CreateMasterCardAsync(
            customer.Id,
            new CreateMasterCardRequest
            {
                MasterCardCode = "MST10001",
                Model = "Box",
                Length = 100m,
            }
        );

        await service.SetArtworkAsync(
            created.Id,
            1,
            "art.png",
            "image/png",
            new MemoryStream(CreatePng())
        );

        var export = await service.ExportAsync(created.Id, 1);

        Assert.Equal("application/pdf", export.ContentType);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(export.Content, 0, 4));
        Assert.True(export.Content.Length > 1000);
    }

    [Fact]
    public async Task MasterCardRevision_EnforcesDatabaseLevelConcurrency()
    {
        await using var first = CreateAuditedContext();
        var customer = await AddCustomerAsync(first, "C-1001");
        var service = new MasterCardService(first);

        var created = await service.CreateMasterCardAsync(
            customer.Id,
            new CreateMasterCardRequest { MasterCardCode = "MST10001", Model = "Box" }
        );

        var revisionId = created.LatestRevision.Id;

        // The first context holds a tracked copy of the revision.
        var tracked = await first.MasterCardRevisions.SingleAsync(item => item.Id == revisionId);

        // A second context updates the same revision, bumping its rowversion.
        await using var second = CreateAuditedContext();
        var other = await second.MasterCardRevisions.SingleAsync(item => item.Id == revisionId);
        other.Model = "Changed elsewhere";
        await second.SaveChangesAsync();

        // Saving the stale copy from the first context is rejected by the database.
        tracked.Model = "Local change";

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => first.SaveChangesAsync());
    }

    private static byte[] CreatePng()
    {
        using var bitmap = new SKBitmap(10, 10);
        bitmap.Erase(SKColors.Red);

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);

        return data.ToArray();
    }

    private async Task<Customer> AddCustomerAsync(
        ErpMesDbContext context,
        string code,
        string name = "Acme Packaging"
    )
    {
        var customer = new Customer
        {
            CustomerCode = code,
            CustomerName = name,
            CurrencyCode = "MYR",
        };

        context.Customers.Add(customer);
        await context.SaveChangesAsync();

        return customer;
    }

    private static async Task<Process> AddProcessAsync(
        ErpMesDbContext context,
        string code,
        string name
    )
    {
        var process = new Process
        {
            ProcessCode = code,
            ProcessName = name,
            ProductionUnits = 100m,
            TimeRequiredMin = 10m,
        };

        context.Processes.Add(process);
        await context.SaveChangesAsync();

        return process;
    }

    private static async Task<BoxType> FirstBoxTypeAsync(ErpMesDbContext context) =>
        await context.BoxTypes.OrderBy(item => item.Id).FirstAsync();
}
