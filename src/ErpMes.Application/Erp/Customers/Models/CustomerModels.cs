using ErpMes.Domain.Erp.Customers;

namespace ErpMes.Application.Erp.Customers.Models;

public sealed record CustomerListItemDto(
    int Id,
    string CustomerCode,
    string CustomerName,
    string? Industry,
    string? OfficeContactNo,
    string? Email,
    string? State,
    string? Country,
    DateOnly CreatedDate
);

public sealed class CustomerDto
{
    public int Id { get; init; }
    public string CustomerCode { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string? ShortName { get; init; }
    public string? CompanyRegNo { get; init; }
    public string? Industry { get; init; }
    public string? Remark { get; init; }

    public string? Address1 { get; init; }
    public string? Address2 { get; init; }
    public string? Address3 { get; init; }
    public string? Address4 { get; init; }
    public string? City { get; init; }
    public string? Postcode { get; init; }
    public string? State { get; init; }
    public string? Country { get; init; }

    public string? OfficeContactNo { get; init; }
    public string? Email { get; init; }
    public string? Fax { get; init; }

    public string Status { get; init; } = string.Empty;

    public string? SalesTaxCode { get; init; }
    public bool SstRegistered { get; init; }
    public string? SstRegistrationNo { get; init; }
    public DateOnly? DateSstVerified { get; init; }

    public string CurrencyCode { get; init; } = "MYR";
    public string? AccountId { get; init; }
    public string? GlCode { get; init; }

    public int? PayTerm { get; init; }
    public string? PayMethod { get; init; }
    public string? PaymentPunctuality { get; init; }

    public bool CreditOk { get; init; }
    public decimal? CreditLimit { get; init; }
    public int? CreditTerm { get; init; }
    public decimal? NewCreditLimit { get; init; }
    public int? NewCreditTerm { get; init; }

    public string? Salesman { get; init; }
    public string? CustomerService { get; init; }

    public DateOnly CreatedDate { get; init; }
    public IReadOnlyList<CustomerContactDto> Contacts { get; init; } = [];
    public IReadOnlyList<CustomerBranchDto> Branches { get; init; } = [];
}

public sealed class CustomerContactDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Position { get; init; }
    public string? Mobile { get; init; }
    public string? Email { get; init; }
    public string? Remarks { get; init; }
}

public sealed class CustomerBranchDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Address { get; init; }
    public string? City { get; init; }
    public string? Postcode { get; init; }
    public string? State { get; init; }
    public string? OfficeNumber { get; init; }
    public string? ContactPerson { get; init; }
    public string? ContactNumber { get; init; }
    public string? Remarks { get; init; }
}

public sealed class CustomerListRequest
{
    public string? Search { get; init; }
    public CustomerStatus? Status { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

/// <summary>
/// Fields shared by the create and update requests. Contacts and branches are submitted with
/// the customer as one aggregate; rows with an id are updated, rows without one are added, and
/// omitted rows are soft-deleted.
/// </summary>
public abstract class CustomerWriteRequest
{
    public string CustomerCode { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string? ShortName { get; init; }
    public string? CompanyRegNo { get; init; }
    public string? Industry { get; init; }
    public string? Remark { get; init; }

    public string? Address1 { get; init; }
    public string? Address2 { get; init; }
    public string? Address3 { get; init; }
    public string? Address4 { get; init; }
    public string? City { get; init; }
    public string? Postcode { get; init; }
    public string? State { get; init; }
    public string? Country { get; init; }

    public string? OfficeContactNo { get; init; }
    public string? Email { get; init; }
    public string? Fax { get; init; }

    public CustomerStatus Status { get; init; } = CustomerStatus.Active;

    public string? SalesTaxCode { get; init; }
    public bool SstRegistered { get; init; } = true;
    public string? SstRegistrationNo { get; init; }
    public DateOnly? DateSstVerified { get; init; }

    public string? CurrencyCode { get; init; } = "MYR";
    public string? AccountId { get; init; }
    public string? GlCode { get; init; }

    public int? PayTerm { get; init; }
    public string? PayMethod { get; init; }
    public string? PaymentPunctuality { get; init; }

    public bool CreditOk { get; init; }
    public decimal? CreditLimit { get; init; }
    public int? CreditTerm { get; init; }
    public decimal? NewCreditLimit { get; init; }
    public int? NewCreditTerm { get; init; }

    public string? Salesman { get; init; }
    public string? CustomerService { get; init; }

    public IReadOnlyList<CustomerContactRequest>? Contacts { get; init; }
    public IReadOnlyList<CustomerBranchRequest>? Branches { get; init; }
}

public sealed class CreateCustomerRequest : CustomerWriteRequest { }

public sealed class UpdateCustomerRequest : CustomerWriteRequest { }

public sealed class CustomerContactRequest
{
    public int? Id { get; init; }
    public string? Name { get; init; }
    public string? Position { get; init; }
    public string? Mobile { get; init; }
    public string? Email { get; init; }
    public string? Remarks { get; init; }
}

public sealed class CustomerBranchRequest
{
    public int? Id { get; init; }
    public string? Name { get; init; }
    public string? Address { get; init; }
    public string? City { get; init; }
    public string? Postcode { get; init; }
    public string? State { get; init; }
    public string? OfficeNumber { get; init; }
    public string? ContactPerson { get; init; }
    public string? ContactNumber { get; init; }
    public string? Remarks { get; init; }
}

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount
)
{
    public int TotalPages => PageSize <= 0 ? 0 : (TotalCount + PageSize - 1) / PageSize;
}
