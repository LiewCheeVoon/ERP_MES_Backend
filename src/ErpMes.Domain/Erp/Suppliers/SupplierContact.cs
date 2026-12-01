using ErpMes.Domain.Common;

namespace ErpMes.Domain.Erp.Suppliers;

/// <summary>
/// A person to contact at a supplier, for example sales or accounts receivable.
/// </summary>
public sealed class SupplierContact : BaseAuditableEntity
{
    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Position { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? Remarks { get; set; }
}
