using ErpMes.Domain.Common;

namespace ErpMes.Domain.Mes.Processes;

/// <summary>
/// A shop-floor operator who can be assigned to production processes.
/// </summary>
public sealed class Operator : BaseAuditableEntity
{
    public string OperatorCode { get; set; } = string.Empty;
    public string OperatorName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
