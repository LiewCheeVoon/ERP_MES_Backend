using ErpMes.Domain.Common;

namespace ErpMes.Domain.Erp.Customers;

/// <summary>
/// A customer account with its billing profile, sales terms, contacts, and branches.
/// </summary>
public sealed class Customer : BaseAuditableEntity
{
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string? ShortName { get; set; }
    public string? CompanyRegNo { get; set; }
    public string? Industry { get; set; }
    public string? Remark { get; set; }

    public string? Address1 { get; set; }
    public string? Address2 { get; set; }
    public string? Address3 { get; set; }
    public string? Address4 { get; set; }
    public string? City { get; set; }
    public string? Postcode { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }

    public string? OfficeContactNo { get; set; }
    public string? Email { get; set; }
    public string? Fax { get; set; }

    public CustomerStatus Status { get; set; } = CustomerStatus.Active;

    /// <summary>Sales tax code maintained by finance, for example SST-01.</summary>
    public string? SalesTaxCode { get; set; }
    public bool SstRegistered { get; set; } = true;
    public string? SstRegistrationNo { get; set; }
    public DateOnly? DateSstVerified { get; set; }

    public string CurrencyCode { get; set; } = "MYR";

    /// <summary>Financial account identifier used by the accounting integration.</summary>
    public string? AccountId { get; set; }

    /// <summary>General ledger code used by the accounting integration.</summary>
    public string? GlCode { get; set; }

    /// <summary>Credit days offered to the customer.</summary>
    public int? PayTerm { get; set; }
    public string? PayMethod { get; set; }
    public string? PaymentPunctuality { get; set; }

    public bool CreditOk { get; set; }
    public decimal? CreditLimit { get; set; }
    public int? CreditTerm { get; set; }
    public decimal? NewCreditLimit { get; set; }
    public int? NewCreditTerm { get; set; }

    public string? Salesman { get; set; }
    public string? CustomerService { get; set; }

    public ICollection<CustomerContact> Contacts { get; set; } = new List<CustomerContact>();
    public ICollection<CustomerBranch> Branches { get; set; } = new List<CustomerBranch>();
}
