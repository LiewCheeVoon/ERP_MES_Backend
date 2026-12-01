using ErpMes.Domain.Erp.Suppliers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ErpMes.Infrastructure.Persistence.Seed;

/// <summary>
/// Seeds a small set of demo suppliers in Development so the supplier screens have data.
/// Runs once; deleted or edited rows are not restored.
/// </summary>
public sealed class SupplierSeeder(ErpMesDbContext context, ILogger<SupplierSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var hasSuppliers = await context
            .Suppliers.IgnoreQueryFilters()
            .AnyAsync(cancellationToken);

        if (hasSuppliers)
        {
            return;
        }

        context.Suppliers.AddRange(BuildSuppliers());
        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded development suppliers.");
    }

    private static List<Supplier> BuildSuppliers() =>
        [
            new()
            {
                SupplierCode = "S-2001",
                SupplierName = "Pacific Paper Mills Sdn Bhd",
                ShortName = "Pacific",
                CompanyRegNo = "445566-U",
                Industry = "Paper",
                Remark = "Primary kraft supplier",
                Address = "Lot 8, Industrial Estate, Port Klang",
                City = "Port Klang",
                Postcode = "42000",
                State = "Selangor",
                Country = "Malaysia",
                OfficeContactNo = "03-3166 7788",
                Email = "sales@pacificpaper.example",
                Fax = "03-3166 7789",
                Status = SupplierStatus.Active,
                CurrencyCode = "MYR",
                PaymentMethod = "CASH",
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
                    new()
                    {
                        Name = "Ahmad Faizal",
                        Position = "Sales Manager",
                        Mobile = "012-900 1122",
                        Email = "faizal@pacificpaper.example",
                        Remarks = "Primary",
                    },
                ],
                Certifications =
                [
                    new()
                    {
                        FscLicenseNo = "FSC-C123456",
                        FscCocNo = "SA-COC-001234",
                        CertExpiryDate = new DateOnly(2027, 6, 30),
                        CertType = "FSC",
                    },
                ],
                BankAccounts =
                [
                    new()
                    {
                        AccountNo = "514012345678",
                        AccountName = "Pacific Paper Mills Sdn Bhd",
                        BankName = "Maybank",
                    },
                ],
            },
            new()
            {
                SupplierCode = "S-2002",
                SupplierName = "Orient Ink Solutions",
                ShortName = "Orient",
                CompanyRegNo = "778899-W",
                Industry = "Chemicals",
                Address = "22 Jalan Teknologi, Cyberjaya",
                City = "Cyberjaya",
                Postcode = "63000",
                State = "Selangor",
                Country = "Malaysia",
                OfficeContactNo = "03-8888 2211",
                Email = "orders@orientink.example",
                Status = SupplierStatus.Active,
                CurrencyCode = "MYR",
                PaymentMethod = "ECR",
                PaymentTerm = 45,
                AccountId = "ACC-OIS-01",
                AccountName = "Orient Ink Solutions",
                BankName = "CIMB",
                GlCode = "GL-2101",
                SstRegistered = false,
            },
            new()
            {
                SupplierCode = "S-2003",
                SupplierName = "Nordic Adhesives APAC",
                ShortName = "Nordic Adh",
                CompanyRegNo = "NL-9900",
                Industry = "Chemicals",
                Remark = "Imported adhesives",
                Address = "Unit 5, Free Trade Zone",
                City = "Penang",
                Postcode = "11900",
                State = "Penang",
                Country = "Malaysia",
                OfficeContactNo = "04-666 3344",
                Email = "ap@nordicadh.example",
                Fax = "04-666 3345",
                Status = SupplierStatus.Active,
                CurrencyCode = "USD",
                PaymentMethod = "T/T",
                PaymentTerm = 60,
                AccountId = "ACC-NAD-01",
                AccountName = "Nordic Adhesives APAC",
                BankName = "HSBC",
                GlCode = "GL-2102",
                SstRegistered = true,
                SalesTaxCode = "SST-02",
                SstRegistrationNo = "W10-1122-33445566",
                DateSstVerified = new DateOnly(2026, 1, 10),
                Contacts =
                [
                    new()
                    {
                        Name = "Lisa Chen",
                        Position = "Account Manager",
                        Mobile = "016-777 8899",
                        Email = "lisa@nordicadh.example",
                    },
                ],
                Certifications =
                [
                    new()
                    {
                        CertExpiryDate = new DateOnly(2026, 12, 31),
                        CertType = "ISO",
                    },
                ],
                BankAccounts =
                [
                    new()
                    {
                        AccountNo = "301234567890",
                        AccountName = "Nordic Adhesives APAC",
                        BankName = "HSBC",
                    },
                ],
            },
        ];
}
