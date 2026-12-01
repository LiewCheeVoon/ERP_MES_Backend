using System.Net.Mail;
using System.Text.RegularExpressions;
using ErpMes.Application.Common.Abstractions;
using ErpMes.Application.Common.Exceptions;
using ErpMes.Application.Common.Interfaces;
using ErpMes.Application.Erp.Customers.Models;
using ErpMes.Domain.Erp.Customers;
using Microsoft.EntityFrameworkCore;

namespace ErpMes.Application.Erp.Customers;

public sealed class CustomerService(IErpMesDbContext context) : ICustomerService, IScopedService
{
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 100;

    private static readonly string[] PayMethods =
    [
        "CASH",
        "ECR",
        "GIRO",
        "BANKADV",
        "T/T",
        "L/C",
    ];

    private static readonly string[] PaymentPunctualityValues =
    [
        "Excellent",
        "Good",
        "Average",
        "Poor",
    ];

    private static readonly int[] PayTerms = [14, 30, 45, 60, 75, 90];

    private static readonly Regex CustomerCodePattern = new(
        "^[A-Z0-9][A-Z0-9\\-_/]*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    public async Task<PagedResult<CustomerListItemDto>> GetCustomersAsync(
        CustomerListRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var page = Math.Max(1, request.Page);
        var pageSize =
            request.PageSize <= 0 ? DefaultPageSize : Math.Min(request.PageSize, MaxPageSize);

        var query = context.Customers.AsNoTracking();

        if (request.Status is { } status)
        {
            query = query.Where(customer => customer.Status == status);
        }

        var search = request.Search?.Trim();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(customer =>
                customer.CustomerCode.Contains(search)
                || customer.CustomerName.Contains(search)
                || (customer.Email != null && customer.Email.Contains(search))
                || (customer.Industry != null && customer.Industry.Contains(search))
                || (customer.City != null && customer.City.Contains(search))
            );
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderBy(customer => customer.CustomerCode)
            .ThenBy(customer => customer.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(customer => new
            {
                customer.Id,
                customer.CustomerCode,
                customer.CustomerName,
                customer.Industry,
                customer.OfficeContactNo,
                customer.Email,
                customer.State,
                customer.Country,
                customer.CreatedAtUtc,
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(row => new CustomerListItemDto(
                row.Id,
                row.CustomerCode,
                row.CustomerName,
                row.Industry,
                row.OfficeContactNo,
                row.Email,
                row.State,
                row.Country,
                DateOnly.FromDateTime(row.CreatedAtUtc)
            ))
            .ToList();

        return new PagedResult<CustomerListItemDto>(items, page, pageSize, totalCount);
    }

    public async Task<CustomerDto> GetCustomerAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        var customer = await context
            .Customers.AsNoTracking()
            .Include(customer => customer.Contacts)
            .Include(customer => customer.Branches)
            .FirstOrDefaultAsync(customer => customer.Id == id, cancellationToken);

        if (customer is null)
        {
            throw new NotFoundException($"Customer {id} was not found.");
        }

        return Map(customer);
    }

    public async Task<CustomerDto> CreateCustomerAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var customer = new Customer();

        ApplyScalars(customer, request);
        await EnsureCodeAvailableAsync(customer.CustomerCode, null, cancellationToken);

        SyncContacts(customer, request.Contacts);
        SyncBranches(customer, request.Branches);

        context.Customers.Add(customer);
        await context.SaveChangesAsync(cancellationToken);

        return Map(customer);
    }

    public async Task<CustomerDto> UpdateCustomerAsync(
        int id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var customer = await LoadForUpdateAsync(id, cancellationToken);

        ApplyScalars(customer, request);
        await EnsureCodeAvailableAsync(customer.CustomerCode, id, cancellationToken);

        SyncContacts(customer, request.Contacts);
        SyncBranches(customer, request.Branches);

        await context.SaveChangesAsync(cancellationToken);

        return Map(customer);
    }

    public Task<CustomerDto> SuspendCustomerAsync(
        int id,
        CancellationToken cancellationToken = default
    ) => SetStatusAsync(id, CustomerStatus.Suspended, cancellationToken);

    public Task<CustomerDto> ActivateCustomerAsync(
        int id,
        CancellationToken cancellationToken = default
    ) => SetStatusAsync(id, CustomerStatus.Active, cancellationToken);

    public async Task DeleteCustomerAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await LoadForUpdateAsync(id, cancellationToken);

        foreach (var contact in customer.Contacts.ToList())
        {
            context.CustomerContacts.Remove(contact);
            customer.Contacts.Remove(contact);
        }

        foreach (var branch in customer.Branches.ToList())
        {
            context.CustomerBranches.Remove(branch);
            customer.Branches.Remove(branch);
        }

        context.Customers.Remove(customer);

        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task<CustomerDto> SetStatusAsync(
        int id,
        CustomerStatus status,
        CancellationToken cancellationToken
    )
    {
        var customer = await LoadForUpdateAsync(id, cancellationToken);

        customer.Status = status;

        await context.SaveChangesAsync(cancellationToken);

        return Map(customer);
    }

    private async Task<Customer> LoadForUpdateAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await context
            .Customers.Include(customer => customer.Contacts)
            .Include(customer => customer.Branches)
            .FirstOrDefaultAsync(customer => customer.Id == id, cancellationToken);

        if (customer is null)
        {
            throw new NotFoundException($"Customer {id} was not found.");
        }

        return customer;
    }

    private async Task EnsureCodeAvailableAsync(
        string customerCode,
        int? excludeId,
        CancellationToken cancellationToken
    )
    {
        var exists = await context.Customers.AnyAsync(
            customer =>
                customer.CustomerCode == customerCode
                && (excludeId == null || customer.Id != excludeId),
            cancellationToken
        );

        if (exists)
        {
            throw new ConflictException($"Customer code '{customerCode}' is already in use.");
        }
    }

    private void SyncContacts(
        Customer customer,
        IReadOnlyList<CustomerContactRequest>? requests
    )
    {
        var existing = customer.Contacts.ToDictionary(contact => contact.Id);
        var retainedIds = new HashSet<int>();

        foreach (var request in requests ?? [])
        {
            var name = RequireText(request.Name, "Contact name", 200);

            if (request.Id is { } id && id > 0)
            {
                if (!existing.TryGetValue(id, out var contact))
                {
                    throw new ValidationException(
                        $"Contact {id} does not belong to this customer."
                    );
                }

                contact.Name = name;
                contact.Position = OptionalText(request.Position, "Contact position", 100);
                contact.Mobile = OptionalText(request.Mobile, "Contact mobile", 50);
                contact.Email = OptionalEmail(request.Email, "Contact email");
                contact.Remarks = OptionalText(request.Remarks, "Contact remarks", 500);

                retainedIds.Add(id);
                continue;
            }

            customer.Contacts.Add(
                new CustomerContact
                {
                    Name = name,
                    Position = OptionalText(request.Position, "Contact position", 100),
                    Mobile = OptionalText(request.Mobile, "Contact mobile", 50),
                    Email = OptionalEmail(request.Email, "Contact email"),
                    Remarks = OptionalText(request.Remarks, "Contact remarks", 500),
                }
            );
        }

        foreach (var contact in existing.Values.Where(item => !retainedIds.Contains(item.Id)))
        {
            context.CustomerContacts.Remove(contact);
            customer.Contacts.Remove(contact);
        }
    }

    private void SyncBranches(
        Customer customer,
        IReadOnlyList<CustomerBranchRequest>? requests
    )
    {
        var existing = customer.Branches.ToDictionary(branch => branch.Id);
        var retainedIds = new HashSet<int>();

        foreach (var request in requests ?? [])
        {
            var name = RequireText(request.Name, "Branch name", 200);

            if (request.Id is { } id && id > 0)
            {
                if (!existing.TryGetValue(id, out var branch))
                {
                    throw new ValidationException(
                        $"Branch {id} does not belong to this customer."
                    );
                }

                ApplyBranch(branch, name, request);
                retainedIds.Add(id);
                continue;
            }

            var newBranch = new CustomerBranch();
            ApplyBranch(newBranch, name, request);
            customer.Branches.Add(newBranch);
        }

        foreach (var branch in existing.Values.Where(item => !retainedIds.Contains(item.Id)))
        {
            context.CustomerBranches.Remove(branch);
            customer.Branches.Remove(branch);
        }
    }

    private static void ApplyBranch(
        CustomerBranch branch,
        string name,
        CustomerBranchRequest request
    )
    {
        branch.Name = name;
        branch.Address = OptionalText(request.Address, "Branch address", 300);
        branch.City = OptionalText(request.City, "Branch city", 100);
        branch.Postcode = OptionalText(request.Postcode, "Branch postcode", 20);
        branch.State = OptionalText(request.State, "Branch state", 100);
        branch.OfficeNumber = OptionalText(request.OfficeNumber, "Branch office number", 50);
        branch.ContactPerson = OptionalText(request.ContactPerson, "Branch contact person", 100);
        branch.ContactNumber = OptionalText(request.ContactNumber, "Branch contact number", 50);
        branch.Remarks = OptionalText(request.Remarks, "Branch remarks", 500);
    }

    private static void ApplyScalars(Customer customer, CustomerWriteRequest request)
    {
        if (!Enum.IsDefined(request.Status))
        {
            throw new ValidationException("Status must be Active or Suspended.");
        }

        customer.CustomerCode = NormalizeCode(request.CustomerCode);
        customer.CustomerName = RequireText(request.CustomerName, "Customer name", 200);
        customer.ShortName = OptionalText(request.ShortName, "Short name", 100);
        customer.CompanyRegNo = OptionalText(
            request.CompanyRegNo,
            "Company registration number",
            50
        );
        customer.Industry = OptionalText(request.Industry, "Industry", 100);
        customer.Remark = OptionalText(request.Remark, "Remark", 1000);

        customer.Address1 = OptionalText(request.Address1, "Address", 200);
        customer.Address2 = OptionalText(request.Address2, "Address", 200);
        customer.Address3 = OptionalText(request.Address3, "Address", 200);
        customer.Address4 = OptionalText(request.Address4, "Address", 200);
        customer.City = OptionalText(request.City, "City", 100);
        customer.Postcode = OptionalText(request.Postcode, "Postcode", 20);
        customer.State = OptionalText(request.State, "State", 100);
        customer.Country = OptionalText(request.Country, "Country", 100);

        customer.OfficeContactNo = OptionalText(
            request.OfficeContactNo,
            "Office contact number",
            50
        );
        customer.Email = OptionalEmail(request.Email, "Email");
        customer.Fax = OptionalText(request.Fax, "Fax", 50);

        customer.Status = request.Status;

        customer.SalesTaxCode = OptionalText(request.SalesTaxCode, "Sales tax code", 20);
        customer.SstRegistered = request.SstRegistered;
        customer.SstRegistrationNo = OptionalText(
            request.SstRegistrationNo,
            "SST registration number",
            50
        );
        customer.DateSstVerified = request.DateSstVerified;

        customer.CurrencyCode = NormalizeCurrency(request.CurrencyCode);
        customer.AccountId = OptionalText(request.AccountId, "Account id", 50);
        customer.GlCode = OptionalText(request.GlCode, "GL code", 50);

        customer.PayTerm = NormalizePayTerm(request.PayTerm);
        customer.PayMethod = NormalizeChoice(request.PayMethod, "Pay method", PayMethods, 20);
        customer.PaymentPunctuality = NormalizeChoice(
            request.PaymentPunctuality,
            "Payment punctuality",
            PaymentPunctualityValues,
            20
        );

        customer.CreditOk = request.CreditOk;
        customer.CreditLimit = NormalizeAmount(request.CreditLimit, "Credit limit");
        customer.CreditTerm = NormalizeDays(request.CreditTerm, "Credit term");
        customer.NewCreditLimit = NormalizeAmount(request.NewCreditLimit, "New credit limit");
        customer.NewCreditTerm = NormalizeDays(request.NewCreditTerm, "New credit term");

        customer.Salesman = OptionalText(request.Salesman, "Salesman", 100);
        customer.CustomerService = OptionalText(
            request.CustomerService,
            "Customer service",
            100
        );
    }

    private static string NormalizeCode(string? value)
    {
        var code = RequireText(value, "Customer code", 30).ToUpperInvariant();

        if (!CustomerCodePattern.IsMatch(code))
        {
            throw new ValidationException(
                "Customer code may only contain letters, digits, hyphens, underscores, and slashes."
            );
        }

        return code;
    }

    private static string NormalizeCurrency(string? value)
    {
        var code = OptionalText(value, "Currency code", 3);

        return code is null ? "MYR" : code.ToUpperInvariant();
    }

    private static int? NormalizePayTerm(int? value)
    {
        if (value is null)
        {
            return null;
        }

        if (!PayTerms.Contains(value.Value))
        {
            throw new ValidationException(
                "Pay term must be one of: 14, 30, 45, 60, 75, 90."
            );
        }

        return value;
    }

    private static string? NormalizeChoice(
        string? value,
        string label,
        IReadOnlyList<string> allowed,
        int maxLength
    )
    {
        var cleaned = OptionalText(value, label, maxLength);

        if (cleaned is null)
        {
            return null;
        }

        foreach (var option in allowed)
        {
            if (string.Equals(option, cleaned, StringComparison.OrdinalIgnoreCase))
            {
                return option;
            }
        }

        throw new ValidationException($"{label} must be one of: {string.Join(", ", allowed)}.");
    }

    private static decimal? NormalizeAmount(decimal? value, string label)
    {
        if (value is < 0)
        {
            throw new ValidationException($"{label} cannot be negative.");
        }

        return value;
    }

    private static int? NormalizeDays(int? value, string label)
    {
        if (value is < 0)
        {
            throw new ValidationException($"{label} cannot be negative.");
        }

        return value;
    }

    private static string RequireText(string? value, string label, int maxLength)
    {
        var cleaned = OptionalText(value, label, maxLength);

        if (cleaned is null)
        {
            throw new ValidationException($"{label} is required.");
        }

        return cleaned;
    }

    private static string? OptionalText(string? value, string label, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();

        if (trimmed.Length > maxLength)
        {
            throw new ValidationException($"{label} cannot exceed {maxLength} characters.");
        }

        return trimmed;
    }

    private static string? OptionalEmail(string? value, string label)
    {
        var email = OptionalText(value, label, 256);

        if (email is null)
        {
            return null;
        }

        if (!MailAddress.TryCreate(email, out _))
        {
            throw new ValidationException($"{label} is not a valid email address.");
        }

        return email;
    }

    private static CustomerDto Map(Customer customer) =>
        new()
        {
            Id = customer.Id,
            CustomerCode = customer.CustomerCode,
            CustomerName = customer.CustomerName,
            ShortName = customer.ShortName,
            CompanyRegNo = customer.CompanyRegNo,
            Industry = customer.Industry,
            Remark = customer.Remark,
            Address1 = customer.Address1,
            Address2 = customer.Address2,
            Address3 = customer.Address3,
            Address4 = customer.Address4,
            City = customer.City,
            Postcode = customer.Postcode,
            State = customer.State,
            Country = customer.Country,
            OfficeContactNo = customer.OfficeContactNo,
            Email = customer.Email,
            Fax = customer.Fax,
            Status = customer.Status.ToString(),
            SalesTaxCode = customer.SalesTaxCode,
            SstRegistered = customer.SstRegistered,
            SstRegistrationNo = customer.SstRegistrationNo,
            DateSstVerified = customer.DateSstVerified,
            CurrencyCode = customer.CurrencyCode,
            AccountId = customer.AccountId,
            GlCode = customer.GlCode,
            PayTerm = customer.PayTerm,
            PayMethod = customer.PayMethod,
            PaymentPunctuality = customer.PaymentPunctuality,
            CreditOk = customer.CreditOk,
            CreditLimit = customer.CreditLimit,
            CreditTerm = customer.CreditTerm,
            NewCreditLimit = customer.NewCreditLimit,
            NewCreditTerm = customer.NewCreditTerm,
            Salesman = customer.Salesman,
            CustomerService = customer.CustomerService,
            CreatedDate = DateOnly.FromDateTime(customer.CreatedAtUtc),
            Contacts = customer
                .Contacts.OrderBy(contact => contact.Id)
                .Select(contact => new CustomerContactDto
                {
                    Id = contact.Id,
                    Name = contact.Name,
                    Position = contact.Position,
                    Mobile = contact.Mobile,
                    Email = contact.Email,
                    Remarks = contact.Remarks,
                })
                .ToList(),
            Branches = customer
                .Branches.OrderBy(branch => branch.Id)
                .Select(branch => new CustomerBranchDto
                {
                    Id = branch.Id,
                    Name = branch.Name,
                    Address = branch.Address,
                    City = branch.City,
                    Postcode = branch.Postcode,
                    State = branch.State,
                    OfficeNumber = branch.OfficeNumber,
                    ContactPerson = branch.ContactPerson,
                    ContactNumber = branch.ContactNumber,
                    Remarks = branch.Remarks,
                })
                .ToList(),
        };
}
