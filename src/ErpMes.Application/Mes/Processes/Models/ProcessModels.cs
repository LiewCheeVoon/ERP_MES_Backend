namespace ErpMes.Application.Mes.Processes.Models;

public sealed record ProcessListItemDto(
    int Id,
    string ProcessCode,
    string ProcessName,
    string? ProcessDescription,
    decimal ProductionUnits,
    decimal TimeRequiredMin,
    string? PerformanceBenchmark,
    DateOnly CreatedDate
);

public sealed class ProcessDto
{
    public int Id { get; init; }
    public string ProcessCode { get; init; } = string.Empty;
    public string ProcessName { get; init; } = string.Empty;
    public string? ProcessDescription { get; init; }
    public decimal ProductionUnits { get; init; }
    public decimal TimeRequiredMin { get; init; }
    public bool SetupRequired { get; init; }
    public decimal SettingTimeMin { get; init; }
    public DateOnly CreatedDate { get; init; }
    public IReadOnlyList<ProcessOperatorDto> Operators { get; init; } = [];
}

public sealed record ProcessOperatorDto(
    int OperatorId,
    string OperatorCode,
    string OperatorName
);

public sealed record OperatorDto(
    int Id,
    string OperatorCode,
    string OperatorName,
    bool IsActive
);

public sealed class ProcessListRequest
{
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

/// <summary>
/// Fields shared by the create and update requests. Operators are submitted with the
/// process as one aggregate list; the server validates the ids and stores their order.
/// </summary>
public abstract class ProcessWriteRequest
{
    public string ProcessCode { get; init; } = string.Empty;
    public string ProcessName { get; init; } = string.Empty;
    public string? ProcessDescription { get; init; }
    public decimal ProductionUnits { get; init; }
    public decimal TimeRequiredMin { get; init; }
    public bool SetupRequired { get; init; }
    public decimal SettingTimeMin { get; init; }
    public IReadOnlyList<int>? OperatorIds { get; init; }
}

public sealed class CreateProcessRequest : ProcessWriteRequest { }

public sealed class UpdateProcessRequest : ProcessWriteRequest { }
