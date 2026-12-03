using ErpMes.Domain.Common;
using ErpMes.Domain.Mes.Processes;

namespace ErpMes.Domain.Erp.MasterCards;

/// <summary>
/// One step in a master card revision's configured process flow. The process display fields
/// are snapshotted at assignment time so later Process Maintenance edits do not rewrite history.
/// </summary>
public sealed class MasterCardProcessStep : BaseAuditableEntity
{
    public int RevisionId { get; set; }
    public MasterCardRevision Revision { get; set; } = null!;

    public int ProcessId { get; set; }
    public Process Process { get; set; } = null!;

    public int SortOrder { get; set; }

    public string ProcessCode { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;
    public decimal ProductionUnits { get; set; }
    public decimal TimeRequiredMin { get; set; }

    /// <summary>Comma-separated snapshot of the qualified operators at assignment time.</summary>
    public string? OperatorNames { get; set; }
}
