using ErpMes.Domain.Common;

namespace ErpMes.Domain.Erp.Customers;

/// <summary>
/// A delivery or administrative site belonging to a customer.
/// </summary>
public sealed class CustomerBranch : BaseAuditableEntity
{
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Postcode { get; set; }
    public string? State { get; set; }
    public string? OfficeNumber { get; set; }
    public string? ContactPerson { get; set; }
    public string? ContactNumber { get; set; }
    public string? Remarks { get; set; }
}
