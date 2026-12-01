using ErpMes.Domain.Common;

namespace ErpMes.Domain.Mes.Processes;

/// <summary>
/// Assignment of an operator to a process, kept in display order.
/// </summary>
public sealed class ProcessOperator : BaseAuditableEntity
{
    public int ProcessId { get; set; }
    public Process Process { get; set; } = null!;

    public int OperatorId { get; set; }
    public Operator Operator { get; set; } = null!;

    public int SortOrder { get; set; }
}
