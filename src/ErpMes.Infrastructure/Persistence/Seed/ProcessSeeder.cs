using ErpMes.Domain.Mes.Processes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ErpMes.Infrastructure.Persistence.Seed;

/// <summary>
/// Seeds the demo operator list and process master in Development so the process screens
/// have data. Runs once; deleted or edited rows are not restored.
/// </summary>
public sealed class ProcessSeeder(ErpMesDbContext context, ILogger<ProcessSeeder> logger)
{
    private static readonly (string Code, string Name)[] OperatorDefinitions =
    [
        ("OP-001", "Ahmad Zaki"),
        ("OP-002", "Lim Wei Sheng"),
        ("OP-003", "Siti Nurhaliza"),
        ("OP-004", "Rajesh Kumar"),
        ("OP-005", "Nur Aisyah"),
        ("OP-006", "Tan Mei Ling"),
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var operators = await EnsureOperatorsAsync(cancellationToken);

        if (await context.Processes.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        context.Processes.AddRange(BuildProcesses(operators));
        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded development processes and operators.");
    }

    private async Task<Dictionary<string, Operator>> EnsureOperatorsAsync(
        CancellationToken cancellationToken
    )
    {
        var operators = await context.Operators.ToDictionaryAsync(
            item => item.OperatorCode,
            cancellationToken
        );

        var added = false;

        foreach (var (code, name) in OperatorDefinitions)
        {
            if (operators.ContainsKey(code))
            {
                continue;
            }

            var item = new Operator
            {
                OperatorCode = code,
                OperatorName = name,
                IsActive = true,
            };

            context.Operators.Add(item);
            operators[code] = item;
            added = true;
        }

        if (added)
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        return operators;
    }

    private static List<Process> BuildProcesses(
        IReadOnlyDictionary<string, Operator> operators
    )
    {
        return
        [
            BuildProcess("PTX", "Flexo", "Printing", 100m, 15m, operators, "OP-001", "OP-002"),
            BuildProcess("SL", "Slitting", "Slitting", 80m, 10m, operators, "OP-001"),
            BuildProcess("DC", "Die-Cutting", "Die-Cutting", 60m, 12m, operators, "OP-002", "OP-003"),
            BuildProcess("SLO", "Slotting", "Slotting", 70m, 10m, operators),
            BuildProcess("AG", "Auto Gluing", "Auto Gluing", 90m, 8m, operators, "OP-004"),
            BuildProcess(
                "SAG",
                "Semi-Auto Gluing",
                "Semi-Auto Gluing",
                50m,
                12m,
                operators,
                "OP-004"
            ),
            BuildProcess("NST", "Nesting", "Nesting", 40m, 15m, operators),
            BuildProcess("STX", "Stitching", "Stitching", 55m, 10m, operators, "OP-003"),
            BuildProcess(
                "SAS",
                "Semi-Auto Stitching",
                "Semi-Auto Stitching",
                45m,
                12m,
                operators,
                "OP-003"
            ),
            BuildProcess("TY", "Tying", "Tying", 100m, 5m, operators),
        ];
    }

    private static Process BuildProcess(
        string code,
        string name,
        string description,
        decimal productionUnits,
        decimal timeRequiredMin,
        IReadOnlyDictionary<string, Operator> operators,
        params string[] operatorCodes
    ) =>
        new()
        {
            ProcessCode = code,
            ProcessName = name,
            ProcessDescription = description,
            ProductionUnits = productionUnits,
            TimeRequiredMin = timeRequiredMin,
            SetupRequired = false,
            SettingTimeMin = 0m,
            Operators = operatorCodes
                .Select(
                    (operatorCode, index) =>
                        new ProcessOperator
                        {
                            Operator = operators[operatorCode],
                            SortOrder = index,
                        }
                )
                .ToList(),
        };
}
