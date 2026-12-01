using ErpMes.Application.Common.Exceptions;
using ErpMes.Application.Erp.Customers;
using ErpMes.Application.Erp.Customers.Models;
using ErpMes.Domain.Erp.Customers;
using ErpMes.Infrastructure.Persistence;
using ErpMes.Infrastructure.Persistence.Interceptors;
using ErpMes.Testing;
using ErpMes.Testing.Database;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ErpMes.Application.Tests;

[Collection(DatabaseCollection.Name)]
public sealed class CustomerServiceTests(SqlServerFixture fixture) : DatabaseTestBase(fixture)
{
    [Fact]
    public async Task CreateCustomer_PersistsProfileContactsAndBranches()
    {
        await using var context = CreateAuditedContext();
        var service = new CustomerService(context);

        var created = await service.CreateCustomerAsync(
            new CreateCustomerRequest
            {
                CustomerCode = " c-2001 ",
                CustomerName = "Acme Packaging",
                Industry = "Packaging",
                City = "Shah Alam",
                Email = "sales@acme.example",
                PayTerm = 30,
                PayMethod = "bankadv",
                PaymentPunctuality = "good",
                Contacts =
                [
                    new CustomerContactRequest
                    {
                        Name = "Alice",
                        Email = "alice@acme.example",
                    },
                ],
                Branches = [new CustomerBranchRequest { Name = "HQ", City = "Shah Alam" }],
            }
        );

        Assert.Equal("C-2001", created.CustomerCode);
        Assert.Equal("BANKADV", created.PayMethod);
        Assert.Equal("Good", created.PaymentPunctuality);
        Assert.Equal("Active", created.Status);
        Assert.Equal("MYR", created.CurrencyCode);
        Assert.Equal(DateOnly.FromDateTime(InitialTime.UtcDateTime), created.CreatedDate);
        Assert.Single(created.Contacts);
        Assert.Single(created.Branches);
        Assert.True(created.Contacts[0].Id > 0);
        Assert.True(created.Branches[0].Id > 0);
    }

    [Fact]
    public async Task CreateCustomer_RequiresCodeAndName()
    {
        await using var context = CreateAuditedContext();
        var service = new CustomerService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateCustomerAsync(
                new CreateCustomerRequest { CustomerCode = " ", CustomerName = "No code" }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateCustomerAsync(
                new CreateCustomerRequest { CustomerCode = "C-2101", CustomerName = "  " }
            )
        );
    }

    [Fact]
    public async Task CreateCustomer_ValidatesFormatAndAllowedValues()
    {
        await using var context = CreateAuditedContext();
        var service = new CustomerService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateCustomerAsync(
                new CreateCustomerRequest { CustomerCode = "C 2102", CustomerName = "Space" }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateCustomerAsync(
                new CreateCustomerRequest
                {
                    CustomerCode = "C-2103",
                    CustomerName = "Bad email",
                    Email = "not-an-email",
                }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateCustomerAsync(
                new CreateCustomerRequest
                {
                    CustomerCode = "C-2104",
                    CustomerName = "Bad term",
                    PayTerm = 33,
                }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateCustomerAsync(
                new CreateCustomerRequest
                {
                    CustomerCode = "C-2105",
                    CustomerName = "Bad method",
                    PayMethod = "CHEQUE",
                }
            )
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateCustomerAsync(
                new CreateCustomerRequest
                {
                    CustomerCode = "C-2106",
                    CustomerName = "Bad credit",
                    CreditLimit = -1m,
                }
            )
        );
    }

    [Fact]
    public async Task CreateCustomer_RejectsDuplicateCode()
    {
        await using var context = CreateAuditedContext();
        var service = new CustomerService(context);

        await service.CreateCustomerAsync(NewRequest("C-2201"));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateCustomerAsync(NewRequest("c-2201"))
        );
    }

    [Fact]
    public async Task GetCustomers_SearchesPagesAndFiltersByStatus()
    {
        await using var context = CreateAuditedContext();
        var service = new CustomerService(context);

        for (var index = 1; index <= 12; index++)
        {
            var city = index % 2 == 0 ? "Penang" : "Kuala Lumpur";

            await service.CreateCustomerAsync(
                new CreateCustomerRequest
                {
                    CustomerCode = $"C-4{index:000}",
                    CustomerName = $"Customer {index}",
                    City = city,
                    Industry = "Packaging",
                    Email = $"customer{index}@acme.example",
                }
            );
        }

        var firstPage = await service.GetCustomersAsync(new CustomerListRequest());

        Assert.Equal(10, firstPage.Items.Count);
        Assert.Equal(12, firstPage.TotalCount);
        Assert.Equal(2, firstPage.TotalPages);
        Assert.Equal("C-4001", firstPage.Items[0].CustomerCode);

        var secondPage = await service.GetCustomersAsync(new CustomerListRequest { Page = 2 });

        Assert.Equal(2, secondPage.Items.Count);

        var penang = await service.GetCustomersAsync(
            new CustomerListRequest { Search = "penang" }
        );

        Assert.Equal(6, penang.TotalCount);

        var byCode = await service.GetCustomersAsync(
            new CustomerListRequest { Search = "c-4011" }
        );

        Assert.Single(byCode.Items);

        var byEmail = await service.GetCustomersAsync(
            new CustomerListRequest { Search = "customer7@" }
        );

        Assert.Single(byEmail.Items);
    }

    [Fact]
    public async Task GetCustomers_FiltersBySuspendedStatus()
    {
        await using var context = CreateAuditedContext();
        var service = new CustomerService(context);

        var active = await service.CreateCustomerAsync(NewRequest("C-4201"));
        await service.CreateCustomerAsync(NewRequest("C-4202"));
        await service.SuspendCustomerAsync(active.Id);

        var suspended = await service.GetCustomersAsync(
            new CustomerListRequest { Status = CustomerStatus.Suspended }
        );

        Assert.Single(suspended.Items);
        Assert.Equal("C-4201", suspended.Items[0].CustomerCode);
    }

    [Fact]
    public async Task UpdateCustomer_UpdatesScalarsAndDiffsChildren()
    {
        await using var context = CreateAuditedContext();
        var service = new CustomerService(context);

        var created = await service.CreateCustomerAsync(
            new CreateCustomerRequest
            {
                CustomerCode = "C-5001",
                CustomerName = "Before",
                Contacts =
                [
                    new CustomerContactRequest { Name = "Alice" },
                    new CustomerContactRequest { Name = "Bob" },
                ],
                Branches =
                [
                    new CustomerBranchRequest { Name = "HQ", City = "Shah Alam" },
                    new CustomerBranchRequest { Name = "Warehouse", City = "Klang" },
                ],
            }
        );

        var alice = created.Contacts[0];
        var bob = created.Contacts[1];
        var hq = created.Branches[0];
        var warehouse = created.Branches[1];

        var updated = await service.UpdateCustomerAsync(
            created.Id,
            new UpdateCustomerRequest
            {
                CustomerCode = "C-5001",
                CustomerName = "After",
                Email = "after@acme.example",
                Contacts =
                [
                    new CustomerContactRequest { Id = alice.Id, Name = "Alice Updated" },
                    new CustomerContactRequest { Name = "Carol" },
                ],
                Branches =
                [
                    new CustomerBranchRequest
                    {
                        Id = warehouse.Id,
                        Name = "Warehouse",
                        City = "Penang",
                    },
                ],
            }
        );

        Assert.Equal("After", updated.CustomerName);
        Assert.Equal("after@acme.example", updated.Email);

        Assert.Equal(2, updated.Contacts.Count);
        Assert.Equal("Alice Updated", updated.Contacts[0].Name);
        Assert.Equal("Carol", updated.Contacts[1].Name);
        Assert.DoesNotContain(updated.Contacts, contact => contact.Id == bob.Id);

        Assert.Single(updated.Branches);
        Assert.Equal(warehouse.Id, updated.Branches[0].Id);
        Assert.Equal("Penang", updated.Branches[0].City);
        Assert.DoesNotContain(updated.Branches, branch => branch.Id == hq.Id);

        await using var verify = Fixture.CreateContext();
        Assert.False(
            await verify.CustomerContacts.AnyAsync(contact => contact.Id == bob.Id)
        );
        Assert.False(await verify.CustomerBranches.AnyAsync(branch => branch.Id == hq.Id));
    }

    [Fact]
    public async Task UpdateCustomer_RejectsCodeChangeToExistingCustomer()
    {
        await using var context = CreateAuditedContext();
        var service = new CustomerService(context);

        await service.CreateCustomerAsync(NewRequest("C-5101"));
        var second = await service.CreateCustomerAsync(NewRequest("C-5102"));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.UpdateCustomerAsync(
                second.Id,
                new UpdateCustomerRequest
                {
                    CustomerCode = "C-5101",
                    CustomerName = second.CustomerName,
                }
            )
        );
    }

    [Fact]
    public async Task UpdateCustomer_RejectsChildFromAnotherCustomer()
    {
        await using var context = CreateAuditedContext();
        var service = new CustomerService(context);

        var first = await service.CreateCustomerAsync(
            new CreateCustomerRequest
            {
                CustomerCode = "C-5201",
                CustomerName = "First",
                Contacts = [new CustomerContactRequest { Name = "Alice" }],
            }
        );

        var second = await service.CreateCustomerAsync(NewRequest("C-5202"));

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.UpdateCustomerAsync(
                second.Id,
                new UpdateCustomerRequest
                {
                    CustomerCode = second.CustomerCode,
                    CustomerName = second.CustomerName,
                    Contacts =
                    [
                        new CustomerContactRequest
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
        var service = new CustomerService(context);

        var created = await service.CreateCustomerAsync(NewRequest("C-5301"));

        var suspended = await service.SuspendCustomerAsync(created.Id);
        Assert.Equal("Suspended", suspended.Status);

        var activated = await service.ActivateCustomerAsync(created.Id);
        Assert.Equal("Active", activated.Status);
    }

    [Fact]
    public async Task DeleteCustomer_SoftDeletesAndFreesCodeForReuse()
    {
        await using var context = CreateAuditedContext();
        var service = new CustomerService(context);

        var created = await service.CreateCustomerAsync(
            new CreateCustomerRequest
            {
                CustomerCode = "C-6001",
                CustomerName = "Delete me",
                Contacts = [new CustomerContactRequest { Name = "Alice" }],
                Branches = [new CustomerBranchRequest { Name = "HQ" }],
            }
        );

        var contactId = created.Contacts[0].Id;
        var branchId = created.Branches[0].Id;

        await service.DeleteCustomerAsync(created.Id);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetCustomerAsync(created.Id));

        var recreated = await service.CreateCustomerAsync(NewRequest("C-6001"));
        Assert.NotEqual(created.Id, recreated.Id);

        await using var verify = Fixture.CreateContext();

        var deleted = await verify
            .Customers.IgnoreQueryFilters()
            .SingleAsync(customer => customer.Id == created.Id);

        Assert.True(deleted.IsDeleted);
        Assert.NotNull(deleted.DeletedAtUtc);

        Assert.True(
            (await verify.CustomerContacts.IgnoreQueryFilters().SingleAsync(c => c.Id == contactId))
                .IsDeleted
        );
        Assert.True(
            (await verify.CustomerBranches.IgnoreQueryFilters().SingleAsync(b => b.Id == branchId))
                .IsDeleted
        );
    }

    [Fact]
    public async Task UnknownCustomer_ThrowsNotFound()
    {
        await using var context = CreateAuditedContext();
        var service = new CustomerService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetCustomerAsync(999_999));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.SuspendCustomerAsync(999_999)
        );

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.DeleteCustomerAsync(999_999)
        );
    }

    private ErpMesDbContext CreateAuditedContext() =>
        Fixture.CreateContext(
            new AuditableEntityInterceptor(new TestCurrentUserService(), TimeProvider)
        );

    private static CreateCustomerRequest NewRequest(string code) =>
        new()
        {
            CustomerCode = code,
            CustomerName = $"Customer {code}",
            Industry = "Packaging",
            City = "Shah Alam",
        };
}
