namespace ErpMes.Domain.Erp.Suppliers;

/// <summary>
/// Lifecycle of a supplier account. Suspended accounts remain visible but should not be
/// used for new purchase documents.
/// </summary>
public enum SupplierStatus
{
    Active = 0,
    Suspended = 1,
}
