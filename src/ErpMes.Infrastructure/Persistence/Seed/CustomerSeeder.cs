using ErpMes.Domain.Erp.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ErpMes.Infrastructure.Persistence.Seed;

/// <summary>
/// Seeds a small set of demo customers in Development so the customer screens have data.
/// Runs once; deleted or edited rows are not restored.
/// </summary>
public sealed class CustomerSeeder(ErpMesDbContext context, ILogger<CustomerSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var hasCustomers = await context
            .Customers.IgnoreQueryFilters()
            .AnyAsync(cancellationToken);

        if (hasCustomers)
        {
            return;
        }

        context.Customers.AddRange(BuildCustomers());
        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded development customers.");
    }

    private static List<Customer> BuildCustomers() =>
        [
            new()
            {
                CustomerCode = "C-1001",
                CustomerName = "Gatta Packaging Sdn Bhd",
                ShortName = "Gatta",
                CompanyRegNo = "123456-A",
                Industry = "Packaging",
                Remark = "Key account",
                Address1 = "12 Jalan Industri",
                Address2 = "Taman Perindustrian",
                City = "Shah Alam",
                Postcode = "40150",
                State = "Selangor",
                Country = "Malaysia",
                OfficeContactNo = "03-1234 5678",
                Email = "sales@gattapack.example",
                Fax = "03-1234 5679",
                Status = CustomerStatus.Active,
                SalesTaxCode = "SST-01",
                SstRegistered = true,
                SstRegistrationNo = "W10-1234-56789012",
                DateSstVerified = new DateOnly(2025, 11, 1),
                CurrencyCode = "MYR",
                AccountId = "ACC-GATTA-01",
                GlCode = "GL-1100",
                PayTerm = 30,
                PayMethod = "BANKADV",
                PaymentPunctuality = "Good",
                CreditOk = true,
                CreditLimit = 150000m,
                CreditTerm = 30,
                Salesman = "Ali Rahman",
                CustomerService = "Siti Aminah",
                Contacts =
                [
                    new()
                    {
                        Name = "Tan Wei Ming",
                        Position = "Purchasing Manager",
                        Mobile = "012-345 6789",
                        Email = "weiming@gattapack.example",
                        Remarks = "Primary",
                    },
                ],
                Branches =
                [
                    new()
                    {
                        Name = "Shah Alam HQ",
                        Address = "12 Jalan Industri",
                        City = "Shah Alam",
                        Postcode = "40150",
                        State = "Selangor",
                        OfficeNumber = "03-1234 5678",
                        ContactPerson = "Tan Wei Ming",
                        ContactNumber = "012-345 6789",
                    },
                ],
            },
            new()
            {
                CustomerCode = "C-1002",
                CustomerName = "Sunrise Foods Trading",
                ShortName = "Sunrise",
                CompanyRegNo = "998877-X",
                Industry = "F&B",
                Address1 = "88 Lorong Merdeka",
                City = "Penang",
                Postcode = "10300",
                State = "Penang",
                Country = "Malaysia",
                OfficeContactNo = "04-222 3344",
                Email = "orders@sunrise.example",
                Status = CustomerStatus.Active,
                SstRegistered = false,
                CurrencyCode = "MYR",
                PayTerm = 14,
                PayMethod = "ECR",
                PaymentPunctuality = "Average",
                CreditOk = false,
                CreditLimit = 25000m,
                CreditTerm = 14,
                NewCreditLimit = 40000m,
                NewCreditTerm = 30,
                Salesman = "Lim Chee Voon",
            },
            new()
            {
                CustomerCode = "C-1003",
                CustomerName = "Nordic Logistics APAC",
                ShortName = "Nordic",
                CompanyRegNo = "NL-4455",
                Industry = "Logistics",
                Remark = "Regional HQ",
                Address1 = "Tower 3, Level 12",
                Address2 = "KL Sentral",
                City = "Kuala Lumpur",
                Postcode = "50470",
                State = "Wilayah Persekutuan",
                Country = "Malaysia",
                OfficeContactNo = "03-9000 1111",
                Email = "ap@nordic.example",
                Fax = "03-9000 1112",
                Status = CustomerStatus.Active,
                SalesTaxCode = "SST-02",
                SstRegistered = true,
                SstRegistrationNo = "W10-9988-11223344",
                DateSstVerified = new DateOnly(2026, 1, 10),
                CurrencyCode = "MYR",
                AccountId = "ACC-NORDIC-01",
                GlCode = "GL-1101",
                PayTerm = 45,
                PayMethod = "GIRO",
                PaymentPunctuality = "Excellent",
                CreditOk = true,
                CreditLimit = 500000m,
                CreditTerm = 45,
                Salesman = "Admin",
                CustomerService = "Cher Vann",
                Contacts =
                [
                    new()
                    {
                        Name = "Emma Berg",
                        Position = "Director",
                        Mobile = "017-888 2211",
                        Email = "emma@nordic.example",
                    },
                ],
                Branches =
                [
                    new()
                    {
                        Name = "KL Sentral",
                        Address = "Tower 3, Level 12",
                        City = "Kuala Lumpur",
                        Postcode = "50470",
                        State = "Wilayah Persekutuan",
                        OfficeNumber = "03-9000 1111",
                        ContactPerson = "Emma Berg",
                        ContactNumber = "017-888 2211",
                        Remarks = "HQ",
                    },
                    new()
                    {
                        Name = "Port Klang",
                        Address = "Westport Warehouse 4",
                        City = "Port Klang",
                        Postcode = "42000",
                        State = "Selangor",
                        OfficeNumber = "03-3166 0000",
                        ContactPerson = "Ravi Kumar",
                        ContactNumber = "016-555 0099",
                    },
                ],
            },
        ];
}
