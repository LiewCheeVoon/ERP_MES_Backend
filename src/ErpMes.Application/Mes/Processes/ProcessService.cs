using System.Globalization;
using System.Text.RegularExpressions;
using ErpMes.Application.Common.Abstractions;
using ErpMes.Application.Common.Exceptions;
using ErpMes.Application.Common.Interfaces;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Mes.Processes.Models;
using ErpMes.Domain.Mes.Processes;
using Microsoft.EntityFrameworkCore;
using static ErpMes.Application.Common.Validation.InputValidation;

namespace ErpMes.Application.Mes.Processes;

public sealed class ProcessService(IErpMesDbContext context) : IProcessService, IScopedService
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    private static readonly Regex ProcessCodePattern = new(
        "^[A-Z0-9][A-Z0-9\\-_/]*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    public async Task<PagedResult<ProcessListItemDto>> GetProcessesAsync(
        ProcessListRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var page = Math.Max(1, request.Page);
        var pageSize =
            request.PageSize <= 0 ? DefaultPageSize : Math.Min(request.PageSize, MaxPageSize);

        var query = context.Processes.AsNoTracking();

        var search = request.Search?.Trim();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(process =>
                process.ProcessCode.Contains(search)
                || process.ProcessName.Contains(search)
                || (
                    process.ProcessDescription != null
                    && process.ProcessDescription.Contains(search)
                )
            );
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderBy(process => process.ProcessCode)
            .ThenBy(process => process.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(process => new
            {
                process.Id,
                process.ProcessCode,
                process.ProcessName,
                process.ProcessDescription,
                process.ProductionUnits,
                process.TimeRequiredMin,
                process.CreatedAtUtc,
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(row => new ProcessListItemDto(
                row.Id,
                row.ProcessCode,
                row.ProcessName,
                row.ProcessDescription,
                row.ProductionUnits,
                row.TimeRequiredMin,
                FormatBenchmark(row.ProductionUnits, row.TimeRequiredMin),
                DateOnly.FromDateTime(row.CreatedAtUtc)
            ))
            .ToList();

        return new PagedResult<ProcessListItemDto>(items, page, pageSize, totalCount);
    }

    public async Task<ProcessDto> GetProcessAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        var process = await context
            .Processes.AsNoTracking()
            .Include(item => item.Operators)
            .ThenInclude(assignment => assignment.Operator)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (process is null)
        {
            throw new NotFoundException($"Process {id} was not found.");
        }

        return Map(process);
    }

    public async Task<ProcessDto> CreateProcessAsync(
        CreateProcessRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var process = new Process();

        ApplyScalars(process, request);
        await EnsureCodeAvailableAsync(process.ProcessCode, null, cancellationToken);
        await SyncOperatorsAsync(process, request.OperatorIds, cancellationToken);

        context.Processes.Add(process);
        await context.SaveChangesAsync(cancellationToken);

        return Map(process);
    }

    public async Task<ProcessDto> UpdateProcessAsync(
        int id,
        UpdateProcessRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var process = await LoadForUpdateAsync(id, cancellationToken);

        ApplyScalars(process, request);
        await EnsureCodeAvailableAsync(process.ProcessCode, id, cancellationToken);
        await SyncOperatorsAsync(process, request.OperatorIds, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        return Map(process);
    }

    public async Task DeleteProcessAsync(int id, CancellationToken cancellationToken = default)
    {
        var process = await LoadForUpdateAsync(id, cancellationToken);

        foreach (var assignment in process.Operators.ToList())
        {
            context.ProcessOperators.Remove(assignment);
            process.Operators.Remove(assignment);
        }

        context.Processes.Remove(process);

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OperatorDto>> GetOperatorsAsync(
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .Operators.AsNoTracking()
            .Where(item => item.IsActive)
            .OrderBy(item => item.OperatorCode)
            .Select(item => new OperatorDto(
                item.Id,
                item.OperatorCode,
                item.OperatorName,
                item.IsActive
            ))
            .ToListAsync(cancellationToken);
    }

    private async Task<Process> LoadForUpdateAsync(int id, CancellationToken cancellationToken)
    {
        var process = await context
            .Processes.Include(item => item.Operators)
            .ThenInclude(assignment => assignment.Operator)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (process is null)
        {
            throw new NotFoundException($"Process {id} was not found.");
        }

        return process;
    }

    private async Task EnsureCodeAvailableAsync(
        string processCode,
        int? excludeId,
        CancellationToken cancellationToken
    )
    {
        var exists = await context.Processes.AnyAsync(
            process =>
                process.ProcessCode == processCode
                && (excludeId == null || process.Id != excludeId),
            cancellationToken
        );

        if (exists)
        {
            throw new ConflictException($"Process code '{processCode}' is already in use.");
        }
    }

    private async Task SyncOperatorsAsync(
        Process process,
        IReadOnlyList<int>? operatorIds,
        CancellationToken cancellationToken
    )
    {
        IReadOnlyList<int> requestedIds = operatorIds ?? [];

        if (requestedIds.Count != requestedIds.Distinct().Count())
        {
            throw new ValidationException("The same operator cannot be assigned more than once.");
        }

        var operatorLookup = new Dictionary<int, Operator>();

        if (requestedIds.Count > 0)
        {
            var operators = await context
                .Operators.Where(item => requestedIds.Contains(item.Id))
                .ToListAsync(cancellationToken);

            operatorLookup = operators.ToDictionary(item => item.Id);

            var missingIds = requestedIds
                .Where(operatorId => !operatorLookup.ContainsKey(operatorId))
                .ToList();

            if (missingIds.Count > 0)
            {
                throw new ValidationException(
                    $"Operator {string.Join(", ", missingIds)} does not exist."
                );
            }

            var inactiveIds = requestedIds
                .Where(operatorId => !operatorLookup[operatorId].IsActive)
                .ToList();

            if (inactiveIds.Count > 0)
            {
                throw new ValidationException(
                    $"Operator {string.Join(", ", inactiveIds)} is not active."
                );
            }
        }

        var existing = process.Operators.ToDictionary(assignment => assignment.OperatorId);
        var retainedIds = new HashSet<int>();

        for (var index = 0; index < requestedIds.Count; index++)
        {
            var operatorId = requestedIds[index];

            if (existing.TryGetValue(operatorId, out var assignment))
            {
                assignment.SortOrder = index;
                retainedIds.Add(operatorId);
                continue;
            }

            process.Operators.Add(
                new ProcessOperator
                {
                    OperatorId = operatorId,
                    Operator = operatorLookup[operatorId],
                    SortOrder = index,
                }
            );
        }

        foreach (
            var assignment in existing.Values.Where(item => !retainedIds.Contains(item.OperatorId))
        )
        {
            context.ProcessOperators.Remove(assignment);
            process.Operators.Remove(assignment);
        }
    }

    private static void ApplyScalars(Process process, ProcessWriteRequest request)
    {
        process.ProcessCode = NormalizeCode(request.ProcessCode);
        process.ProcessName = RequireText(request.ProcessName, "Process name", 200);
        process.ProcessDescription = OptionalText(
            request.ProcessDescription,
            "Process description",
            500
        );

        process.ProductionUnits = RequireNonNegative(request.ProductionUnits, "Production units");
        process.TimeRequiredMin = RequireNonNegative(
            request.TimeRequiredMin,
            "Time required in minutes"
        );

        process.SetupRequired = request.SetupRequired;
        process.SettingTimeMin = request.SetupRequired
            ? RequireNonNegative(request.SettingTimeMin, "Setting time in minutes")
            : 0m;
    }

    private static string NormalizeCode(string? value)
    {
        var code = RequireText(value, "Process code", 20).ToUpperInvariant();

        if (!ProcessCodePattern.IsMatch(code))
        {
            throw new ValidationException(
                "Process code may only contain letters, digits, hyphens, underscores, and slashes."
            );
        }

        return code;
    }

    /// <summary>
    /// Matches the reference UI: the benchmark is units per minute, shown with up to two
    /// decimals, and blank when no time has been captured.
    /// </summary>
    private static string? FormatBenchmark(decimal productionUnits, decimal timeRequiredMin)
    {
        if (timeRequiredMin <= 0)
        {
            return null;
        }

        var unitsPerMinute = Math.Round(
            productionUnits / timeRequiredMin,
            2,
            MidpointRounding.AwayFromZero
        );

        return $"{unitsPerMinute.ToString("0.##", CultureInfo.InvariantCulture)} units / minute";
    }

    private static ProcessDto Map(Process process) =>
        new()
        {
            Id = process.Id,
            ProcessCode = process.ProcessCode,
            ProcessName = process.ProcessName,
            ProcessDescription = process.ProcessDescription,
            ProductionUnits = process.ProductionUnits,
            TimeRequiredMin = process.TimeRequiredMin,
            SetupRequired = process.SetupRequired,
            SettingTimeMin = process.SettingTimeMin,
            CreatedDate = DateOnly.FromDateTime(process.CreatedAtUtc),
            Operators = process
                .Operators.OrderBy(assignment => assignment.SortOrder)
                .ThenBy(assignment => assignment.Id)
                .Select(assignment => new ProcessOperatorDto(
                    assignment.OperatorId,
                    assignment.Operator.OperatorCode,
                    assignment.Operator.OperatorName
                ))
                .ToList(),
        };
}
