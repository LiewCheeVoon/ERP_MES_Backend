using ErpMes.Domain.Common;

namespace ErpMes.Domain.Erp.MasterCards;

/// <summary>
/// Append-only record of a price change. One entry is written for every create, update, and
/// delete of a current price, preserving the prior commercial values.
/// </summary>
public sealed class MasterCardPriceHistory : BaseAuditableEntity
{
    public int MasterCardId { get; set; }
    public MasterCard MasterCard { get; set; } = null!;

    public string PackageCode { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal PackagePrice { get; set; }
    public string? Remarks { get; set; }
    public string CurrencyCode { get; set; } = "MYR";

    public PriceChangeType ChangeType { get; set; }
}
