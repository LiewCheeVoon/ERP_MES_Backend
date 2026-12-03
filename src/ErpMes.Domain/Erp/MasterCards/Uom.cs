using ErpMes.Domain.Common;

namespace ErpMes.Domain.Erp.MasterCards;

/// <summary>
/// A unit-of-measure lookup used by the master card picker, for example MM or FT.
/// </summary>
public sealed class Uom : BaseAuditableEntity
{
    public string Code { get; set; } = string.Empty;
}
