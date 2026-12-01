using ErpMes.Domain.Erp.Suppliers;

namespace ErpMes.Application.Erp.Suppliers.Models;

public sealed record SupplierListItemDto(
    int Id,
    string SupplierCode,
    string SupplierName,
    string? Industry,
    string? OfficeContactNo,
    string? Email,
    string? State,
    string? Country,
    string Status,
    DateOnly CreatedDate
);

public sealed class SupplierDto
{
    public int Id { get; init; }
    public string SupplierCode { get; init; } = string.Empty;
    public string SupplierName { get; init; } = string.Empty;
    public string? ShortName { get; init; }
    public string? CompanyRegNo { get; init; }
    public string? Industry { get; init; }
    public string? Remark { get; init; }

    public string? Address { get; init; }
    public string? City { get; init; }
    public string? Postcode { get; init; }
    public string? State { get; init; }
    public string? Country { get; init; }

    public string? OfficeContactNo { get; init; }
    public string? Email { get; init; }
    public string? Fax { get; init; }

    public string Status { get; init; } = string.Empty;

    public string CurrencyCode { get; init; } = "MYR";
    public string? PaymentMethod { get; init; }
    public int? PaymentTerm { get; init; }

    public string? AccountId { get; init; }
    public string? AccountName { get; init; }
    public string? BankName { get; init; }
    public string? GlCode { get; init; }

    public bool SstRegistered { get; init; }
    public string? SalesTaxCode { get; init; }
    public string? SstRegistrationNo { get; init; }
    public DateOnly? DateSstVerified { get; init; }

    public DateOnly CreatedDate { get; init; }
    public IReadOnlyList<SupplierContactDto> Contacts { get; init; } = [];
    public IReadOnlyList<SupplierCertificationDto> Certifications { get; init; } = [];
    public IReadOnlyList<SupplierBankAccountDto> BankAccounts { get; init; } = [];
}

public sealed class SupplierContactDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Position { get; init; }
    public string? Mobile { get; init; }
    public string? Email { get; init; }
    public string? Remarks { get; init; }
}

public sealed class SupplierCertificationDto
{
    public int Id { get; init; }
    public string? FscLicenseNo { get; init; }
    public string? FscCocNo { get; init; }
    public DateOnly? CertExpiryDate { get; init; }
    public string CertType { get; init; } = string.Empty;
}

public sealed class SupplierBankAccountDto
{
    public int Id { get; init; }
    public string AccountNo { get; init; } = string.Empty;
    public string AccountName { get; init; } = string.Empty;
    public string? BankName { get; init; }
}

public sealed class SupplierListRequest
{
    public string? Search { get; init; }
    public SupplierStatus? Status { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

/// <summary>
/// Fields shared by the create and update requests. Contacts, certifications, and bank
/// accounts are submitted with the supplier as one aggregate; rows with an id are updated,
/// rows without one are added, and omitted rows are soft-deleted.
/// </summary>
public abstract class SupplierWriteRequest
{
    public string SupplierCode { get; init; } = string.Empty;
    public string SupplierName { get; init; } = string.Empty;
    public string? ShortName { get; init; }
    public string? CompanyRegNo { get; init; }
    public string? Industry { get; init; }
    public string? Remark { get; init; }

    public string? Address { get; init; }
    public string? City { get; init; }
    public string? Postcode { get; init; }
    public string? State { get; init; }
    public string? Country { get; init; }

    public string? OfficeContactNo { get; init; }
    public string? Email { get; init; }
    public string? Fax { get; init; }

    public SupplierStatus Status { get; init; } = SupplierStatus.Active;

    public string? CurrencyCode { get; init; } = "MYR";
    public string? PaymentMethod { get; init; }
    public int? PaymentTerm { get; init; }

    public string? AccountId { get; init; }
    public string? AccountName { get; init; }
    public string? BankName { get; init; }
    public string? GlCode { get; init; }

    public bool SstRegistered { get; init; }
    public string? SalesTaxCode { get; init; }
    public string? SstRegistrationNo { get; init; }
    public DateOnly? DateSstVerified { get; init; }

    public IReadOnlyList<SupplierContactRequest>? Contacts { get; init; }
    public IReadOnlyList<SupplierCertificationRequest>? Certifications { get; init; }
    public IReadOnlyList<SupplierBankAccountRequest>? BankAccounts { get; init; }
}

public sealed class CreateSupplierRequest : SupplierWriteRequest { }

public sealed class UpdateSupplierRequest : SupplierWriteRequest { }

public sealed class SupplierContactRequest
{
    public int? Id { get; init; }
    public string? Name { get; init; }
    public string? Position { get; init; }
    public string? Mobile { get; init; }
    public string? Email { get; init; }
    public string? Remarks { get; init; }
}

public sealed class SupplierCertificationRequest
{
    public int? Id { get; init; }
    public string? FscLicenseNo { get; init; }
    public string? FscCocNo { get; init; }
    public DateOnly? CertExpiryDate { get; init; }
    public string? CertType { get; init; }
}

public sealed class SupplierBankAccountRequest
{
    public int? Id { get; init; }
    public string? AccountNo { get; init; }
    public string? AccountName { get; init; }
    public string? BankName { get; init; }
}
