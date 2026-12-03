using ErpMes.Domain.Erp.Customers;
using ErpMes.Domain.Erp.MasterCards;
using ErpMes.Domain.Mes.Processes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ErpMes.Infrastructure.Persistence.Seed;

/// <summary>
/// Seeds the master-card lookups (box types and UOMs) and a small set of demo master cards
/// in Development so the master card screens have data. Runs once; deleted or edited rows are
/// not restored.
/// </summary>
public sealed class MasterCardSeeder(ErpMesDbContext context, ILogger<MasterCardSeeder> logger)
{
    private static readonly (string Code, string Name)[] BoxTypeDefinitions =
    [
        ("CTN", "CARTON"),
        ("5PANEL", "5 PANELS CARTON"),
        ("ABAR", "ANGLEBOARD"),
        ("BOD", "BOARD"),
        ("CSSC", "CENTER SPECIAL SLOTTED CONTAINER"),
        ("DCB", "DIE CUT BOX"),
        ("DCMOULD", "DC MOULD CHARGES"),
    ];

    private static readonly string[] UomDefinitions = ["MM", "M", "FT", "YD", "MU"];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var boxTypes = await EnsureBoxTypesAsync(cancellationToken);
        var uoms = await EnsureUomsAsync(cancellationToken);

        if (await context.MasterCards.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var customer = await context.Customers
            .FirstOrDefaultAsync(item => item.CustomerCode == "C-1001", cancellationToken);

        if (customer is null)
        {
            logger.LogWarning("Skipping master card seed: demo customer C-1001 was not found.");
            return;
        }

        var processes = await context.Processes
            .ToDictionaryAsync(item => item.ProcessCode, cancellationToken);

        context.MasterCards.AddRange(
            BuildCompactBrakeFluid(customer, boxTypes, uoms, processes),
            BuildBottomTray(customer, boxTypes, uoms, processes),
            BuildAngleBoard(customer, boxTypes, uoms, processes)
        );

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded development master cards and lookups.");
    }

    private async Task<Dictionary<string, BoxType>> EnsureBoxTypesAsync(
        CancellationToken cancellationToken
    )
    {
        var existing = await context.BoxTypes.ToDictionaryAsync(
            item => item.Code,
            cancellationToken
        );

        var added = false;

        foreach (var (code, name) in BoxTypeDefinitions)
        {
            if (existing.ContainsKey(code))
            {
                continue;
            }

            var item = new BoxType { Code = code, Name = name };
            context.BoxTypes.Add(item);
            existing[code] = item;
            added = true;
        }

        if (added)
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        return existing;
    }

    private async Task<Dictionary<string, Uom>> EnsureUomsAsync(CancellationToken cancellationToken)
    {
        var existing = await context.Uoms.ToDictionaryAsync(item => item.Code, cancellationToken);

        var added = false;

        foreach (var code in UomDefinitions)
        {
            if (existing.ContainsKey(code))
            {
                continue;
            }

            var item = new Uom { Code = code };
            context.Uoms.Add(item);
            existing[code] = item;
            added = true;
        }

        if (added)
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        return existing;
    }

    private static MasterCard BuildCompactBrakeFluid(
        Customer customer,
        IReadOnlyDictionary<string, BoxType> boxTypes,
        IReadOnlyDictionary<string, Uom> uoms,
        IReadOnlyDictionary<string, Process> processes
    )
    {
        var card = new MasterCard
        {
            MasterCardCode = "MST10001",
            Customer = customer,
            IsActive = true,
        };

        var revision = new MasterCardRevision
        {
            Version = 1,
            Model = "COMPACT BRAKE FLUID DOT 3",
            PartCode = "PWPCT02031",
            BoxTypeId = boxTypes["CTN"].Id,
            UomId = uoms["MM"].Id,
            BoardQuality = "W180/M150/M150/M150/TL180",
            FluteType = "BA",
            Fsc = false,
            Length = 396m,
            Width = 308m,
            Height = 187m,
            NumberOfPrintingColor = 2,
            Colour1 = "BLACK_AQT900",
            Colour2 = "ORANGE PMS",
            ShippingRequirements = "10PCS/BUNDLE",
        };

        AddStep(revision, processes, "PTX", 0);
        AddStep(revision, processes, "DC", 1);
        AddStep(revision, processes, "SL", 2);

        card.Revisions.Add(revision);

        card.Prices.Add(
            new MasterCardPrice
            {
                PackageCode = "PKG-A",
                Quantity = 1m,
                PackagePrice = 4.5m,
                Remarks = "Initial commercial book",
                CurrencyCode = customer.CurrencyCode,
            }
        );

        return card;
    }

    private static MasterCard BuildBottomTray(
        Customer customer,
        IReadOnlyDictionary<string, BoxType> boxTypes,
        IReadOnlyDictionary<string, Uom> uoms,
        IReadOnlyDictionary<string, Process> processes
    )
    {
        var card = new MasterCard
        {
            MasterCardCode = "MST10002",
            Customer = customer,
            IsActive = true,
        };

        var revision = new MasterCardRevision
        {
            Version = 1,
            Model = "BOTTOM TRAY PTAC",
            PartCode = "TRAY-001",
            BoxTypeId = boxTypes["5PANEL"].Id,
            UomId = uoms["MM"].Id,
            Length = 500m,
            Width = 400m,
            Height = 50m,
            NumberOfPrintingColor = 0,
        };

        AddStep(revision, processes, "SLO", 0);
        AddStep(revision, processes, "SAG", 1);

        card.Revisions.Add(revision);

        return card;
    }

    private static MasterCard BuildAngleBoard(
        Customer customer,
        IReadOnlyDictionary<string, BoxType> boxTypes,
        IReadOnlyDictionary<string, Uom> uoms,
        IReadOnlyDictionary<string, Process> processes
    )
    {
        var card = new MasterCard
        {
            MasterCardCode = "MST10003",
            Customer = customer,
            IsActive = true,
        };

        var revision = new MasterCardRevision
        {
            Version = 1,
            Model = "Angle Board Pack",
            PartCode = "AB-100",
            BoxTypeId = boxTypes["ABAR"].Id,
            UomId = uoms["MM"].Id,
            Length = 1000m,
            Width = 50m,
            Height = 50m,
            NumberOfPrintingColor = 0,
        };

        AddStep(revision, processes, "SL", 0);
        AddStep(revision, processes, "TY", 1);

        card.Revisions.Add(revision);

        return card;
    }

    private static void AddStep(
        MasterCardRevision revision,
        IReadOnlyDictionary<string, Process> processes,
        string processCode,
        int sortOrder
    )
    {
        if (!processes.TryGetValue(processCode, out var process))
        {
            return;
        }

        revision.Steps.Add(
            new MasterCardProcessStep
            {
                ProcessId = process.Id,
                SortOrder = sortOrder,
                ProcessCode = process.ProcessCode,
                ProcessName = process.ProcessName,
                ProductionUnits = process.ProductionUnits,
                TimeRequiredMin = process.TimeRequiredMin,
                OperatorNames = string.Join(
                    ", ",
                    process
                        .Operators.OrderBy(item => item.SortOrder)
                        .Select(item => item.Operator.OperatorName)
                ),
            }
        );
    }
}
