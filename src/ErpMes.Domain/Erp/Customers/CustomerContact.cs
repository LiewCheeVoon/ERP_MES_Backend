using ErpMes.Domain.Common;

namespace ErpMes.Domain.Erp.Customers;

/// <summary>
/// A person to contact at a customer, for example purchasing or accounts payable.
/// </summary>
public sealed class CustomerContact : BaseAuditableEntity
{
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Position { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? Remarks { get; set; }
}
