using ErpMes.Domain.Common;

namespace ErpMes.Domain.Mes.Processes;

/// <summary>
/// A production process in the process master, with its performance benchmark and the
/// operators qualified to run it.
/// </summary>
public sealed class Process : BaseAuditableEntity
{
    public string ProcessCode { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;
    public string? ProcessDescription { get; set; }

    /// <summary>Units produced by one run of the process.</summary>
    public decimal ProductionUnits { get; set; }

    /// <summary>Minutes required to produce <see cref="ProductionUnits"/>.</summary>
    public decimal TimeRequiredMin { get; set; }

    public bool SetupRequired { get; set; }

    /// <summary>Setup/setting minutes; zero when <see cref="SetupRequired"/> is false.</summary>
    public decimal SettingTimeMin { get; set; }

    public ICollection<ProcessOperator> Operators { get; set; } = new List<ProcessOperator>();
}
