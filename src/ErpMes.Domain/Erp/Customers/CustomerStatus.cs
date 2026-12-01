namespace ErpMes.Domain.Erp.Customers;

/// <summary>
/// Lifecycle of a customer account. Suspended accounts remain visible but should not be
/// used for new sales documents.
/// </summary>
public enum CustomerStatus
{
    Active = 0,
    Suspended = 1,
}
