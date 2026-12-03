using ErpMes.Domain.Common;
using ErpMes.Domain.Erp.Customers;

namespace ErpMes.Domain.Erp.MasterCards;

/// <summary>
/// A customer-owned product master card. The card carries a stable identity and status;
/// its specification, process routing, and artwork live on versioned revisions.
/// </summary>
public sealed class MasterCard : BaseAuditableEntity
{
    public string MasterCardCode { get; set; } = string.Empty;

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public bool IsActive { get; set; } = true;

    public ICollection<MasterCardRevision> Revisions { get; set; } = new List<MasterCardRevision>();
    public ICollection<MasterCardPrice> Prices { get; set; } = new List<MasterCardPrice>();
}
