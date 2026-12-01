using System.Text.RegularExpressions;
using ErpMes.Application.Common.Abstractions;
using ErpMes.Application.Common.Exceptions;
using ErpMes.Application.Common.Interfaces;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.Suppliers.Models;
using ErpMes.Domain.Erp.Suppliers;
using Microsoft.EntityFrameworkCore;
using static ErpMes.Application.Common.Validation.InputValidation;

namespace ErpMes.Application.Erp.Suppliers;

public sealed class SupplierService(IErpMesDbContext context) : ISupplierService, IScopedService
{
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 100;

    private static readonly string[] PaymentMethods =
    [
        "CASH",
        "ECR",
        "BANKADV",
        "T/T",
        "L/C",
    ];

    private static readonly int[] PaymentTerms = [30, 45, 60, 75];

    private static readonly Regex SupplierCodePattern = new(
        "^[A-Z0-9][A-Z0-9\\-_/]*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    public async Task<PagedResult<SupplierListItemDto>> GetSuppliersAsync(
        SupplierListRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var page = Math.Max(1, request.Page);
        var pageSize =
            request.PageSize <= 0 ? DefaultPageSize : Math.Min(request.PageSize, MaxPageSize);

        var query = context.Suppliers.AsNoTracking();

        if (request.Status is { } status)
        {
            query = query.Where(supplier => supplier.Status == status);
        }

        var search = request.Search?.Trim();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(supplier =>
                supplier.SupplierCode.Contains(search)
                || supplier.SupplierName.Contains(search)
                || (supplier.Email != null && supplier.Email.Contains(search))
                || (supplier.Industry != null && supplier.Industry.Contains(search))
                || (supplier.City != null && supplier.City.Contains(search))
                || (supplier.State != null && supplier.State.Contains(search))
                || (supplier.Country != null && supplier.Country.Contains(search))
            );
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderBy(supplier => supplier.SupplierCode)
            .ThenBy(supplier => supplier.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(supplier => new
            {
                supplier.Id,
                supplier.SupplierCode,
                supplier.SupplierName,
                supplier.Industry,
                supplier.OfficeContactNo,
                supplier.Email,
                supplier.State,
                supplier.Country,
                supplier.Status,
                supplier.CreatedAtUtc,
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(row => new SupplierListItemDto(
                row.Id,
                row.SupplierCode,
                row.SupplierName,
                row.Industry,
                row.OfficeContactNo,
                row.Email,
                row.State,
                row.Country,
                row.Status.ToString(),
                DateOnly.FromDateTime(row.CreatedAtUtc)
            ))
            .ToList();

        return new PagedResult<SupplierListItemDto>(items, page, pageSize, totalCount);
    }

    public async Task<SupplierDto> GetSupplierAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        var supplier = await context
            .Suppliers.AsNoTracking()
            .Include(supplier => supplier.Contacts)
            .Include(supplier => supplier.Certifications)
            .Include(supplier => supplier.BankAccounts)
            .FirstOrDefaultAsync(supplier => supplier.Id == id, cancellationToken);

        if (supplier is null)
        {
            throw new NotFoundException($"Supplier {id} was not found.");
        }

        return Map(supplier);
    }

    public async Task<SupplierDto> CreateSupplierAsync(
        CreateSupplierRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var supplier = new Supplier();

        ApplyScalars(supplier, request);
        await EnsureCodeAvailableAsync(supplier.SupplierCode, null, cancellationToken);

        SyncContacts(supplier, request.Contacts);
        SyncCertifications(supplier, request.Certifications);
        SyncBankAccounts(supplier, request.BankAccounts);

        context.Suppliers.Add(supplier);
        await context.SaveChangesAsync(cancellationToken);

        return Map(supplier);
    }

    public async Task<SupplierDto> UpdateSupplierAsync(
        int id,
        UpdateSupplierRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var supplier = await LoadForUpdateAsync(id, cancellationToken);

        ApplyScalars(supplier, request);
        await EnsureCodeAvailableAsync(supplier.SupplierCode, id, cancellationToken);

        SyncContacts(supplier, request.Contacts);
        SyncCertifications(supplier, request.Certifications);
        SyncBankAccounts(supplier, request.BankAccounts);

        await context.SaveChangesAsync(cancellationToken);

        return Map(supplier);
    }

    public Task<SupplierDto> SuspendSupplierAsync(
        int id,
        CancellationToken cancellationToken = default
    ) => SetStatusAsync(id, SupplierStatus.Suspended, cancellationToken);

    public Task<SupplierDto> ActivateSupplierAsync(
        int id,
        CancellationToken cancellationToken = default
    ) => SetStatusAsync(id, SupplierStatus.Active, cancellationToken);

    public async Task DeleteSupplierAsync(int id, CancellationToken cancellationToken = default)
    {
        var supplier = await LoadForUpdateAsync(id, cancellationToken);

        foreach (var contact in supplier.Contacts.ToList())
        {
            context.SupplierContacts.Remove(contact);
            supplier.Contacts.Remove(contact);
        }

        foreach (var certification in supplier.Certifications.ToList())
        {
            context.SupplierCertifications.Remove(certification);
            supplier.Certifications.Remove(certification);
        }

        foreach (var bankAccount in supplier.BankAccounts.ToList())
        {
            context.SupplierBankAccounts.Remove(bankAccount);
            supplier.BankAccounts.Remove(bankAccount);
        }

        context.Suppliers.Remove(supplier);

        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task<SupplierDto> SetStatusAsync(
        int id,
        SupplierStatus status,
        CancellationToken cancellationToken
    )
    {
        var supplier = await LoadForUpdateAsync(id, cancellationToken);

        supplier.Status = status;

        await context.SaveChangesAsync(cancellationToken);

        return Map(supplier);
    }

    private async Task<Supplier> LoadForUpdateAsync(int id, CancellationToken cancellationToken)
    {
        var supplier = await context
            .Suppliers.Include(supplier => supplier.Contacts)
            .Include(supplier => supplier.Certifications)
            .Include(supplier => supplier.BankAccounts)
            .FirstOrDefaultAsync(supplier => supplier.Id == id, cancellationToken);

        if (supplier is null)
        {
            throw new NotFoundException($"Supplier {id} was not found.");
        }

        return supplier;
    }

    private async Task EnsureCodeAvailableAsync(
        string supplierCode,
        int? excludeId,
        CancellationToken cancellationToken
    )
    {
        var exists = await context.Suppliers.AnyAsync(
            supplier =>
                supplier.SupplierCode == supplierCode
                && (excludeId == null || supplier.Id != excludeId),
            cancellationToken
        );

        if (exists)
        {
            throw new ConflictException($"Supplier code '{supplierCode}' is already in use.");
        }
    }

    private void SyncContacts(
        Supplier supplier,
        IReadOnlyList<SupplierContactRequest>? requests
    )
    {
        var existing = supplier.Contacts.ToDictionary(contact => contact.Id);
        var retainedIds = new HashSet<int>();

        foreach (var request in requests ?? [])
        {
            var name = RequireText(request.Name, "Contact name", 200);

            if (request.Id is { } id && id > 0)
            {
                if (!existing.TryGetValue(id, out var contact))
                {
                    throw new ValidationException(
                        $"Contact {id} does not belong to this supplier."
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

            supplier.Contacts.Add(
                new SupplierContact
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
            context.SupplierContacts.Remove(contact);
            supplier.Contacts.Remove(contact);
        }
    }

    private void SyncCertifications(
        Supplier supplier,
        IReadOnlyList<SupplierCertificationRequest>? requests
    )
    {
        var existing = supplier.Certifications.ToDictionary(certification => certification.Id);
        var retainedIds = new HashSet<int>();

        foreach (var request in requests ?? [])
        {
            var certType =
                OptionalText(request.CertType, "Certification type", 50) ?? "FSC";

            if (request.Id is { } id && id > 0)
            {
                if (!existing.TryGetValue(id, out var certification))
                {
                    throw new ValidationException(
                        $"Certification {id} does not belong to this supplier."
                    );
                }

                ApplyCertification(certification, certType, request);
                retainedIds.Add(id);
                continue;
            }

            var newCertification = new SupplierCertification();
            ApplyCertification(newCertification, certType, request);
            supplier.Certifications.Add(newCertification);
        }

        foreach (
            var certification in existing.Values.Where(item => !retainedIds.Contains(item.Id))
        )
        {
            context.SupplierCertifications.Remove(certification);
            supplier.Certifications.Remove(certification);
        }
    }

    private static void ApplyCertification(
        SupplierCertification certification,
        string certType,
        SupplierCertificationRequest request
    )
    {
        certification.FscLicenseNo = OptionalText(
            request.FscLicenseNo,
            "FSC license number",
            50
        );
        certification.FscCocNo = OptionalText(request.FscCocNo, "FSC COC number", 50);
        certification.CertExpiryDate = request.CertExpiryDate;
        certification.CertType = certType;
    }

    private void SyncBankAccounts(
        Supplier supplier,
        IReadOnlyList<SupplierBankAccountRequest>? requests
    )
    {
        var existing = supplier.BankAccounts.ToDictionary(account => account.Id);
        var retainedIds = new HashSet<int>();

        foreach (var request in requests ?? [])
        {
            var accountNo = RequireText(request.AccountNo, "Bank account number", 50);
            var accountName = RequireText(request.AccountName, "Bank account name", 200);

            if (request.Id is { } id && id > 0)
            {
                if (!existing.TryGetValue(id, out var account))
                {
                    throw new ValidationException(
                        $"Bank account {id} does not belong to this supplier."
                    );
                }

                account.AccountNo = accountNo;
                account.AccountName = accountName;
                account.BankName = OptionalText(request.BankName, "Bank name", 100);

                retainedIds.Add(id);
                continue;
            }

            supplier.BankAccounts.Add(
                new SupplierBankAccount
                {
                    AccountNo = accountNo,
                    AccountName = accountName,
                    BankName = OptionalText(request.BankName, "Bank name", 100),
                }
            );
        }

        foreach (var account in existing.Values.Where(item => !retainedIds.Contains(item.Id)))
        {
            context.SupplierBankAccounts.Remove(account);
            supplier.BankAccounts.Remove(account);
        }
    }

    private static void ApplyScalars(Supplier supplier, SupplierWriteRequest request)
    {
        if (!Enum.IsDefined(request.Status))
        {
            throw new ValidationException("Status must be Active or Suspended.");
        }

        supplier.SupplierCode = NormalizeCode(request.SupplierCode);
        supplier.SupplierName = RequireText(request.SupplierName, "Supplier name", 200);
        supplier.ShortName = OptionalText(request.ShortName, "Short name", 100);
        supplier.CompanyRegNo = OptionalText(
            request.CompanyRegNo,
            "Company registration number",
            50
        );
        supplier.Industry = OptionalText(request.Industry, "Industry", 100);
        supplier.Remark = OptionalText(request.Remark, "Remark", 1000);

        supplier.Address = OptionalText(request.Address, "Address", 300);
        supplier.City = OptionalText(request.City, "City", 100);
        supplier.Postcode = OptionalText(request.Postcode, "Postcode", 20);
        supplier.State = OptionalText(request.State, "State", 100);
        supplier.Country = OptionalText(request.Country, "Country", 100);

        supplier.OfficeContactNo = OptionalText(
            request.OfficeContactNo,
            "Office contact number",
            50
        );
        supplier.Email = OptionalEmail(request.Email, "Email");
        supplier.Fax = OptionalText(request.Fax, "Fax", 50);

        supplier.Status = request.Status;

        supplier.CurrencyCode = NormalizeCurrency(request.CurrencyCode);
        supplier.PaymentMethod = NormalizeChoice(
            request.PaymentMethod,
            "Payment method",
            PaymentMethods,
            20
        );
        supplier.PaymentTerm = NormalizePaymentTerm(request.PaymentTerm);

        supplier.AccountId = OptionalText(request.AccountId, "Account id", 50);
        supplier.AccountName = OptionalText(request.AccountName, "Account name", 200);
        supplier.BankName = OptionalText(request.BankName, "Bank name", 100);
        supplier.GlCode = OptionalText(request.GlCode, "GL code", 50);

        supplier.SstRegistered = request.SstRegistered;
        supplier.SalesTaxCode = OptionalText(request.SalesTaxCode, "Sales tax code", 20);
        supplier.SstRegistrationNo = OptionalText(
            request.SstRegistrationNo,
            "SST registration number",
            50
        );
        supplier.DateSstVerified = request.DateSstVerified;
    }

    private static string NormalizeCode(string? value)
    {
        var code = RequireText(value, "Supplier code", 30).ToUpperInvariant();

        if (!SupplierCodePattern.IsMatch(code))
        {
            throw new ValidationException(
                "Supplier code may only contain letters, digits, hyphens, underscores, and slashes."
            );
        }

        return code;
    }

    private static int? NormalizePaymentTerm(int? value)
    {
        if (value is null)
        {
            return null;
        }

        if (!PaymentTerms.Contains(value.Value))
        {
            throw new ValidationException(
                "Payment term must be one of: 30, 45, 60, 75."
            );
        }

        return value;
    }

    private static SupplierDto Map(Supplier supplier) =>
        new()
        {
            Id = supplier.Id,
            SupplierCode = supplier.SupplierCode,
            SupplierName = supplier.SupplierName,
            ShortName = supplier.ShortName,
            CompanyRegNo = supplier.CompanyRegNo,
            Industry = supplier.Industry,
            Remark = supplier.Remark,
            Address = supplier.Address,
            City = supplier.City,
            Postcode = supplier.Postcode,
            State = supplier.State,
            Country = supplier.Country,
            OfficeContactNo = supplier.OfficeContactNo,
            Email = supplier.Email,
            Fax = supplier.Fax,
            Status = supplier.Status.ToString(),
            CurrencyCode = supplier.CurrencyCode,
            PaymentMethod = supplier.PaymentMethod,
            PaymentTerm = supplier.PaymentTerm,
            AccountId = supplier.AccountId,
            AccountName = supplier.AccountName,
            BankName = supplier.BankName,
            GlCode = supplier.GlCode,
            SstRegistered = supplier.SstRegistered,
            SalesTaxCode = supplier.SalesTaxCode,
            SstRegistrationNo = supplier.SstRegistrationNo,
            DateSstVerified = supplier.DateSstVerified,
            CreatedDate = DateOnly.FromDateTime(supplier.CreatedAtUtc),
            Contacts = supplier
                .Contacts.OrderBy(contact => contact.Id)
                .Select(contact => new SupplierContactDto
                {
                    Id = contact.Id,
                    Name = contact.Name,
                    Position = contact.Position,
                    Mobile = contact.Mobile,
                    Email = contact.Email,
                    Remarks = contact.Remarks,
                })
                .ToList(),
            Certifications = supplier
                .Certifications.OrderBy(certification => certification.Id)
                .Select(certification => new SupplierCertificationDto
                {
                    Id = certification.Id,
                    FscLicenseNo = certification.FscLicenseNo,
                    FscCocNo = certification.FscCocNo,
                    CertExpiryDate = certification.CertExpiryDate,
                    CertType = certification.CertType,
                })
                .ToList(),
            BankAccounts = supplier
                .BankAccounts.OrderBy(account => account.Id)
                .Select(account => new SupplierBankAccountDto
                {
                    Id = account.Id,
                    AccountNo = account.AccountNo,
                    AccountName = account.AccountName,
                    BankName = account.BankName,
                })
                .ToList(),
        };
}
