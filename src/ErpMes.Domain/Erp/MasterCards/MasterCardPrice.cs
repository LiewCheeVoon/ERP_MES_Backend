using ErpMes.Domain.Common;

namespace ErpMes.Domain.Erp.MasterCards;

/// <summary>
/// A current price for a master card. Pricing belongs to the card (shared across technical
/// revisions); the package code and quantity pair identify one current price.
/// </summary>
public sealed class MasterCardPrice : BaseAuditableEntity
{
    public int MasterCardId { get; set; }
    public MasterCard MasterCard { get; set; } = null!;

    public string PackageCode { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal PackagePrice { get; set; }
    public string? Remarks { get; set; }

    /// <summary>Currency captured from the customer when the price was recorded.</summary>
    public string CurrencyCode { get; set; } = "MYR";
}
