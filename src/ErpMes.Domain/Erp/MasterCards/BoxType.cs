using ErpMes.Domain.Common;

namespace ErpMes.Domain.Erp.MasterCards;

/// <summary>
/// A carton/box type lookup used by the master card picker, for example CTN — CARTON.
/// </summary>
public sealed class BoxType : BaseAuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
