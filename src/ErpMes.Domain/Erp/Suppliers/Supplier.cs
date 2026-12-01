using ErpMes.Domain.Common;

namespace ErpMes.Domain.Erp.Suppliers;

/// <summary>
/// A supplier account with its purchasing profile, payment terms, contacts, and
/// compliance/bank records.
/// </summary>
public sealed class Supplier : BaseAuditableEntity
{
    public string SupplierCode { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public string? ShortName { get; set; }
    public string? CompanyRegNo { get; set; }
    public string? Industry { get; set; }
    public string? Remark { get; set; }

    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Postcode { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }

    public string? OfficeContactNo { get; set; }
    public string? Email { get; set; }
    public string? Fax { get; set; }

    public SupplierStatus Status { get; set; } = SupplierStatus.Active;

    public string CurrencyCode { get; set; } = "MYR";

    /// <summary>Payment method used for supplier invoices, for example BANKADV or T/T.</summary>
    public string? PaymentMethod { get; set; }

    /// <summary>Payment term in days, for example 30 or 45.</summary>
    public int? PaymentTerm { get; set; }

    /// <summary>Financial account identifier used by the accounting integration.</summary>
    public string? AccountId { get; set; }

    public string? AccountName { get; set; }

    /// <summary>Bank used for the main supplier account.</summary>
    public string? BankName { get; set; }

    /// <summary>General ledger code used by the accounting integration.</summary>
    public string? GlCode { get; set; }

    public bool SstRegistered { get; set; }

    /// <summary>Sales tax code maintained by finance, for example SST-01.</summary>
    public string? SalesTaxCode { get; set; }

    public string? SstRegistrationNo { get; set; }
    public DateOnly? DateSstVerified { get; set; }

    public ICollection<SupplierContact> Contacts { get; set; } = new List<SupplierContact>();
    public ICollection<SupplierCertification> Certifications { get; set; } =
        new List<SupplierCertification>();
    public ICollection<SupplierBankAccount> BankAccounts { get; set; } =
        new List<SupplierBankAccount>();
}
