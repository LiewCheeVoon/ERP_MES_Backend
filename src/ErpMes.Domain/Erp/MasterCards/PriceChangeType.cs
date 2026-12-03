namespace ErpMes.Domain.Erp.MasterCards;

/// <summary>
/// The kind of change recorded by a <see cref="MasterCardPriceHistory"/> entry.
/// </summary>
public enum PriceChangeType
{
    Created = 0,
    Updated = 1,
    Deleted = 2,
}
