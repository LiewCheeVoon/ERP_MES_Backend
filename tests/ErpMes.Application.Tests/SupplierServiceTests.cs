using ErpMes.Application.Common.Exceptions;
using ErpMes.Application.Erp.Suppliers;
using ErpMes.Application.Erp.Suppliers.Models;
using ErpMes.Domain.Erp.Suppliers;
using ErpMes.Infrastructure.Persistence;
using ErpMes.Testing.Database;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ErpMes.Application.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class SupplierServiceTests(SqlServerFixture fixture) : DatabaseTestBase(fixture)
{
    [Fact]
    public async Task CreateSupplier_PersistsProfileAndChildren()
    {
        await using var context = CreateAuditedContext();
        var service = new SupplierService(context);

        var created = await service.CreateSupplierAsync(
            new CreateSupplierRequest
            {
                SupplierCode = " s-2001 ",
                SupplierName = "Pacific Paper Mills",
                ShortName = "Pacific",
                CompanyRegNo = "445566-U",
                Industry = "Paper",
                Remark = "Primary supplier",
                Address = "Lot 8, Port Klang",
                City = "Port Klang",
                Postcode = "42000",
                State = "Selangor",
                Country = "Malaysia",
                OfficeContactNo = "03-3166 7788",
                Email = "sales@pacific.example",
                Fax = "03-3166 7789",
                PaymentMethod = "cash",
                PaymentTerm = 30,
                AccountId = "ACC-PPM-01",
                AccountName = "Pacific Paper Mills",
                BankName = "Maybank",
                GlCode = "GL-2100",
                SstRegistered = true,
                SalesTaxCode = "SST-01",
                SstRegistrationNo = "W10-5566-77889900",
                DateSstVerified = new DateOnly(2025, 11, 1),
                Contacts =
                [
                    new SupplierContactRequest
                    {
                        Name = "Ahmad Faizal",
                        Position = "Sales Manager",
                        Mobile = "012-900 1122",
                        Email = "faizal@pacific.example",
                        Remarks = "Primary",
                    },
                ],
                Certifications =
                [
                    new SupplierCertificationRequest
                    {
                        FscLicenseNo = "FSC-C123456",
                        FscCocNo = "SA-COC-001234",
                        CertExpiryDate = new DateOnly(2027, 6, 30),
                    },
                ],
                BankAccounts =
                [
                    new SupplierBankAccountRequest
                    {
                        AccountNo = "514012345678",
                        AccountName = "Pacific Paper Mills Sdn Bhd",
                        BankName = "Maybank",
                    },
                ],
            }
        );

        Assert.Equal("S-2001", created.SupplierCode);
        Assert.Equal("Pacific Paper Mills", created.SupplierName);
        Assert.Equal("Paper", created.Industry);
        Assert.Equal("CASH", created.PaymentMethod);
        Assert.Equal(30, created.PaymentTerm);
        Assert.Equal("Active", created.Status);
        Assert.Equal("MYR", created.CurrencyCode);
        Assert.True(created.SstRegistered);
        Assert.Equal(DateOnly.FromDateTime(InitialTime.UtcDateTime), created.CreatedDate);

        Assert.Single(created.Contacts);
        Assert.True(created.Contacts[0].Id > 0);
        Assert.Single(created.Certifications);
        Assert.Equal("FSC", created.Certifications[0].CertType);
        Assert.True(created.Certifications[0].Id > 0);
        Assert.Single(created.BankAccounts);
        Assert.True(created.BankAccounts[0].Id > 0);
    }

    [Fact]
    public async Task CreateSupplier_RequiresCodeAndName()
    {
        await using var context = CreateAuditedContext();
        var service = new SupplierService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateSupplierAsync(
                new CreateSupplierRequest { SupplierCode = " ", SupplierName = "No code" }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateSupplierAsync(
                new CreateSupplierRequest { SupplierCode = "S-2101", SupplierName = "  " }
            )
        );
    }

    [Fact]
    public async Task CreateSupplier_ValidatesFormatAndAllowedValues()
    {
        await using var context = CreateAuditedContext();
        var service = new SupplierService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateSupplierAsync(
                new CreateSupplierRequest { SupplierCode = "S 2102", SupplierName = "Space" }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateSupplierAsync(
                new CreateSupplierRequest
                {
                    SupplierCode = "S-2103",
                    SupplierName = "Bad email",
                    Email = "not-an-email",
                }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateSupplierAsync(
                new CreateSupplierRequest
                {
                    SupplierCode = "S-2104",
                    SupplierName = "Bad method",
                    PaymentMethod = "GIRO",
                }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateSupplierAsync(
                new CreateSupplierRequest
                {
                    SupplierCode = "S-2105",
                    SupplierName = "Bad term",
                    PaymentTerm = 14,
                }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateSupplierAsync(
                new CreateSupplierRequest
                {
                    SupplierCode = "S-2106",
                    SupplierName = "Bad contact",
                    Contacts = [new SupplierContactRequest { Name = " " }],
                }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateSupplierAsync(
                new CreateSupplierRequest
                {
                    SupplierCode = "S-2107",
                    SupplierName = "Bad bank account",
                    BankAccounts =
                    [
                        new SupplierBankAccountRequest
                        {
                            AccountNo = "123",
                            AccountName = " ",
                        },
                    ],
                }
            )
        );
    }

    [Fact]
    public async Task CreateSupplier_RejectsDuplicateCode()
    {
        await using var context = CreateAuditedContext();
        var service = new SupplierService(context);

        await service.CreateSupplierAsync(NewRequest("S-2201"));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateSupplierAsync(NewRequest("s-2201"))
        );
    }

    [Fact]
    public async Task GetSuppliers_SearchesPagesAndFiltersByStatus()
    {
        await using var context = CreateAuditedContext();
        var service = new SupplierService(context);

        for (var index = 1; index <= 12; index++)
        {
            var city = index % 2 == 0 ? "Penang" : "Shah Alam";
            var country = index == 3 ? "Singapore" : "Malaysia";

            await service.CreateSupplierAsync(
                new CreateSupplierRequest
                {
                    SupplierCode = $"S-4{index:000}",
                    SupplierName = $"Supplier {index}",
                    City = city,
                    State = index % 2 == 0 ? "Penang" : "Selangor",
                    Country = country,
                    Industry = "Paper",
                    Email = $"supplier{index}@acme.example",
                }
            );
        }

        var firstPage = await service.GetSuppliersAsync(new SupplierListRequest());

        Assert.Equal(10, firstPage.Items.Count);
        Assert.Equal(12, firstPage.TotalCount);
        Assert.Equal(2, firstPage.TotalPages);
        Assert.Equal("S-4001", firstPage.Items[0].SupplierCode);

        var secondPage = await service.GetSuppliersAsync(
            new SupplierListRequest { Page = 2 }
        );

        Assert.Equal(2, secondPage.Items.Count);

        var penang = await service.GetSuppliersAsync(
            new SupplierListRequest { Search = "penang" }
        );

        Assert.Equal(6, penang.TotalCount);

        var singapore = await service.GetSuppliersAsync(
            new SupplierListRequest { Search = "singapore" }
        );

        Assert.Single(singapore.Items);

        var byEmail = await service.GetSuppliersAsync(
            new SupplierListRequest { Search = "supplier7@" }
        );

        Assert.Single(byEmail.Items);
    }

    [Fact]
    public async Task GetSuppliers_FiltersBySuspendedStatus()
    {
        await using var context = CreateAuditedContext();
        var service = new SupplierService(context);

        var active = await service.CreateSupplierAsync(NewRequest("S-4201"));
        await service.CreateSupplierAsync(NewRequest("S-4202"));
        await service.SuspendSupplierAsync(active.Id);

        var suspended = await service.GetSuppliersAsync(
            new SupplierListRequest { Status = SupplierStatus.Suspended }
        );

        Assert.Single(suspended.Items);
        Assert.Equal("S-4201", suspended.Items[0].SupplierCode);
        Assert.Equal("Suspended", suspended.Items[0].Status);
    }

    [Fact]
    public async Task UpdateSupplier_UpdatesScalarsAndDiffsChildren()
    {
        await using var context = CreateAuditedContext();
        var service = new SupplierService(context);

        var created = await service.CreateSupplierAsync(
            new CreateSupplierRequest
            {
                SupplierCode = "S-5001",
                SupplierName = "Before",
                Contacts =
                [
                    new SupplierContactRequest { Name = "Alice" },
                    new SupplierContactRequest { Name = "Bob" },
                ],
                Certifications =
                [
                    new SupplierCertificationRequest
                    {
                        FscLicenseNo = "FSC-OLD",
                        CertExpiryDate = new DateOnly(2027, 1, 1),
                    },
                ],
                BankAccounts =
                [
                    new SupplierBankAccountRequest
                    {
                        AccountNo = "111",
                        AccountName = "First Account",
                        BankName = "Maybank",
                    },
                    new SupplierBankAccountRequest
                    {
                        AccountNo = "222",
                        AccountName = "Second Account",
                        BankName = "CIMB",
                    },
                ],
            }
        );

        var alice = created.Contacts[0];
        var bob = created.Contacts[1];
        var certification = created.Certifications[0];
        var firstAccount = created.BankAccounts[0];
        var secondAccount = created.BankAccounts[1];

        var updated = await service.UpdateSupplierAsync(
            created.Id,
            new UpdateSupplierRequest
            {
                SupplierCode = "S-5001",
                SupplierName = "After",
                Email = "after@acme.example",
                PaymentMethod = "T/T",
                PaymentTerm = 45,
                Contacts =
                [
                    new SupplierContactRequest { Id = alice.Id, Name = "Alice Updated" },
                    new SupplierContactRequest { Name = "Carol" },
                ],
                Certifications =
                [
                    new SupplierCertificationRequest
                    {
                        Id = certification.Id,
                        FscLicenseNo = "FSC-NEW",
                        CertType = "ISO",
                        CertExpiryDate = new DateOnly(2028, 2, 2),
                    },
                ],
                BankAccounts =
                [
                    new SupplierBankAccountRequest
                    {
                        Id = secondAccount.Id,
                        AccountNo = "222",
                        AccountName = "Second Account",
                        BankName = "HSBC",
                    },
                ],
            }
        );

        Assert.Equal("After", updated.SupplierName);
        Assert.Equal("after@acme.example", updated.Email);
        Assert.Equal("T/T", updated.PaymentMethod);
        Assert.Equal(45, updated.PaymentTerm);

        Assert.Equal(2, updated.Contacts.Count);
        Assert.Equal("Alice Updated", updated.Contacts[0].Name);
        Assert.Equal("Carol", updated.Contacts[1].Name);
        Assert.DoesNotContain(updated.Contacts, contact => contact.Id == bob.Id);

        Assert.Single(updated.Certifications);
        Assert.Equal("FSC-NEW", updated.Certifications[0].FscLicenseNo);
        Assert.Equal("ISO", updated.Certifications[0].CertType);

        Assert.Single(updated.BankAccounts);
        Assert.Equal(secondAccount.Id, updated.BankAccounts[0].Id);
        Assert.Equal("HSBC", updated.BankAccounts[0].BankName);
        Assert.DoesNotContain(updated.BankAccounts, account => account.Id == firstAccount.Id);

        await using var verify = Fixture.CreateContext();
        Assert.False(
            await verify.SupplierContacts.AnyAsync(contact => contact.Id == bob.Id)
        );
        Assert.False(
            await verify.SupplierBankAccounts.AnyAsync(account => account.Id == firstAccount.Id)
        );
    }

    [Fact]
    public async Task UpdateSupplier_RejectsCodeChangeToExistingSupplier()
    {
        await using var context = CreateAuditedContext();
        var service = new SupplierService(context);

        await service.CreateSupplierAsync(NewRequest("S-5101"));
        var second = await service.CreateSupplierAsync(NewRequest("S-5102"));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.UpdateSupplierAsync(
                second.Id,
                new UpdateSupplierRequest
                {
                    SupplierCode = "S-5101",
                    SupplierName = second.SupplierName,
                }
            )
        );
    }

    [Fact]
    public async Task UpdateSupplier_RejectsChildFromAnotherSupplier()
    {
        await using var context = CreateAuditedContext();
        var service = new SupplierService(context);

        var first = await service.CreateSupplierAsync(
            new CreateSupplierRequest
            {
                SupplierCode = "S-5201",
                SupplierName = "First",
                Contacts = [new SupplierContactRequest { Name = "Alice" }],
            }
        );

        var second = await service.CreateSupplierAsync(NewRequest("S-5202"));

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.UpdateSupplierAsync(
                second.Id,
                new UpdateSupplierRequest
                {
                    SupplierCode = second.SupplierCode,
                    SupplierName = second.SupplierName,
                    Contacts =
                    [
                        new SupplierContactRequest
                        {
                            Id = first.Contacts[0].Id,
                            Name = "Hijacked",
                        },
                    ],
                }
            )
        );
    }

    [Fact]
    public async Task SuspendAndActivate_ToggleStatus()
    {
        await using var context = CreateAuditedContext();
        var service = new SupplierService(context);

        var created = await service.CreateSupplierAsync(NewRequest("S-5301"));

        var suspended = await service.SuspendSupplierAsync(created.Id);
        Assert.Equal("Suspended", suspended.Status);

        var activated = await service.ActivateSupplierAsync(created.Id);
        Assert.Equal("Active", activated.Status);
    }

    [Fact]
    public async Task DeleteSupplier_SoftDeletesAndFreesCodeForReuse()
    {
        await using var context = CreateAuditedContext();
        var service = new SupplierService(context);

        var created = await service.CreateSupplierAsync(
            new CreateSupplierRequest
            {
                SupplierCode = "S-6001",
                SupplierName = "Delete me",
                Contacts = [new SupplierContactRequest { Name = "Alice" }],
                Certifications = [new SupplierCertificationRequest { CertType = "FSC" }],
                BankAccounts =
                [
                    new SupplierBankAccountRequest
                    {
                        AccountNo = "123",
                        AccountName = "Account",
                    },
                ],
            }
        );

        var contactId = created.Contacts[0].Id;
        var certificationId = created.Certifications[0].Id;
        var bankAccountId = created.BankAccounts[0].Id;

        await service.DeleteSupplierAsync(created.Id);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.GetSupplierAsync(created.Id)
        );

        var recreated = await service.CreateSupplierAsync(NewRequest("S-6001"));
        Assert.NotEqual(created.Id, recreated.Id);

        await using var verify = Fixture.CreateContext();

        var deleted = await verify
            .Suppliers.IgnoreQueryFilters()
            .SingleAsync(supplier => supplier.Id == created.Id);

        Assert.True(deleted.IsDeleted);
        Assert.NotNull(deleted.DeletedAtUtc);

        Assert.True(
            (
                await verify
                    .SupplierContacts.IgnoreQueryFilters()
                    .SingleAsync(contact => contact.Id == contactId)
            ).IsDeleted
        );
        Assert.True(
            (
                await verify
                    .SupplierCertifications.IgnoreQueryFilters()
                    .SingleAsync(certification => certification.Id == certificationId)
            ).IsDeleted
        );
        Assert.True(
            (
                await verify
                    .SupplierBankAccounts.IgnoreQueryFilters()
                    .SingleAsync(account => account.Id == bankAccountId)
            ).IsDeleted
        );
    }

    [Fact]
    public async Task UnknownSupplier_ThrowsNotFound()
    {
        await using var context = CreateAuditedContext();
        var service = new SupplierService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetSupplierAsync(999_999));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.SuspendSupplierAsync(999_999)
        );

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.DeleteSupplierAsync(999_999)
        );
    }

    private static CreateSupplierRequest NewRequest(string code) =>
        new()
        {
            SupplierCode = code,
            SupplierName = $"Supplier {code}",
            Industry = "Paper",
            City = "Shah Alam",
        };
}
