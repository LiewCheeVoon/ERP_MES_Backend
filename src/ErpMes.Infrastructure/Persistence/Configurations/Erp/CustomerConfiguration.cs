using ErpMes.Domain.Erp.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Erp;

internal sealed class CustomerConfiguration : AuditableEntityConfiguration<Customer>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("ERP_CUSTOMERS");

        builder.Property(e => e.CustomerCode).IsRequired().HasMaxLength(30);
        builder.Property(e => e.CustomerName).IsRequired().HasMaxLength(200);
        builder.Property(e => e.ShortName).HasMaxLength(100);
        builder.Property(e => e.CompanyRegNo).HasMaxLength(50);
        builder.Property(e => e.Industry).HasMaxLength(100);
        builder.Property(e => e.Remark).HasMaxLength(1000);

        builder.Property(e => e.Address1).HasMaxLength(200);
        builder.Property(e => e.Address2).HasMaxLength(200);
        builder.Property(e => e.Address3).HasMaxLength(200);
        builder.Property(e => e.Address4).HasMaxLength(200);
        builder.Property(e => e.City).HasMaxLength(100);
        builder.Property(e => e.Postcode).HasMaxLength(20);
        builder.Property(e => e.State).HasMaxLength(100);
        builder.Property(e => e.Country).HasMaxLength(100);

        builder.Property(e => e.OfficeContactNo).HasMaxLength(50);
        builder.Property(e => e.Email).HasMaxLength(256);
        builder.Property(e => e.Fax).HasMaxLength(50);

        builder
            .Property(e => e.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(CustomerStatus.Active);

        builder.Property(e => e.SalesTaxCode).HasMaxLength(20);
        builder.Property(e => e.SstRegistered).IsRequired().HasDefaultValue(true);
        builder.Property(e => e.SstRegistrationNo).HasMaxLength(50);
        builder.Property(e => e.DateSstVerified);

        builder
            .Property(e => e.CurrencyCode)
            .IsRequired()
            .HasMaxLength(3)
            .HasDefaultValue("MYR");
        builder.Property(e => e.AccountId).HasMaxLength(50);
        builder.Property(e => e.GlCode).HasMaxLength(50);

        builder.Property(e => e.PayTerm);
        builder.Property(e => e.PayMethod).HasMaxLength(20);
        builder.Property(e => e.PaymentPunctuality).HasMaxLength(20);

        builder.Property(e => e.CreditOk).IsRequired().HasDefaultValue(false);
        builder.Property(e => e.CreditLimit).HasPrecision(18, 2);
        builder.Property(e => e.CreditTerm);
        builder.Property(e => e.NewCreditLimit).HasPrecision(18, 2);
        builder.Property(e => e.NewCreditTerm);

        builder.Property(e => e.Salesman).HasMaxLength(100);
        builder.Property(e => e.CustomerService).HasMaxLength(100);

        builder
            .HasIndex(e => e.CustomerCode)
            .IsUnique()
            .HasDatabaseName("IX_ERP_CUSTOMERS_CUSTOMER_CODE")
            .HasFilter("[IS_DELETED] = 0");

        builder.HasIndex(e => e.CustomerName).HasDatabaseName("IX_ERP_CUSTOMERS_CUSTOMER_NAME");

        builder.HasIndex(e => e.Status).HasDatabaseName("IX_ERP_CUSTOMERS_STATUS");
    }
}
