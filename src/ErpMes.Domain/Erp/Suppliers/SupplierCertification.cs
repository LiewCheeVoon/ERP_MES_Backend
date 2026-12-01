using ErpMes.Domain.Common;

namespace ErpMes.Domain.Erp.Suppliers;

/// <summary>
/// A compliance certification held by a supplier, for example FSC or ISO.
/// </summary>
public sealed class SupplierCertification : BaseAuditableEntity
{
    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;

    public string? FscLicenseNo { get; set; }
    public string? FscCocNo { get; set; }
    public DateOnly? CertExpiryDate { get; set; }
    public string CertType { get; set; } = "FSC";
}
