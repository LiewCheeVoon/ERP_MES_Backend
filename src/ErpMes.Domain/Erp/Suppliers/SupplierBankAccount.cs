using ErpMes.Domain.Common;

namespace ErpMes.Domain.Erp.Suppliers;

/// <summary>
/// A bank account used to pay a supplier.
/// </summary>
public sealed class SupplierBankAccount : BaseAuditableEntity
{
    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;

    public string AccountNo { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string? BankName { get; set; }
}
