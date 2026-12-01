using ErpMes.Domain.Erp.Suppliers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Erp;

internal sealed class SupplierConfiguration : AuditableEntityConfiguration<Supplier>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("ERP_SUPPLIERS");

        builder.Property(e => e.SupplierCode).IsRequired().HasMaxLength(30);
        builder.Property(e => e.SupplierName).IsRequired().HasMaxLength(200);
        builder.Property(e => e.ShortName).HasMaxLength(100);
        builder.Property(e => e.CompanyRegNo).HasMaxLength(50);
        builder.Property(e => e.Industry).HasMaxLength(100);
        builder.Property(e => e.Remark).HasMaxLength(1000);

        builder.Property(e => e.Address).HasMaxLength(300);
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
            .HasDefaultValue(SupplierStatus.Active);

        builder
            .Property(e => e.CurrencyCode)
            .IsRequired()
            .HasMaxLength(3)
            .HasDefaultValue("MYR");
        builder.Property(e => e.PaymentMethod).HasMaxLength(20);
        builder.Property(e => e.PaymentTerm);

        builder.Property(e => e.AccountId).HasMaxLength(50);
        builder.Property(e => e.AccountName).HasMaxLength(200);
        builder.Property(e => e.BankName).HasMaxLength(100);
        builder.Property(e => e.GlCode).HasMaxLength(50);

        builder.Property(e => e.SstRegistered).IsRequired().HasDefaultValue(false);
        builder.Property(e => e.SalesTaxCode).HasMaxLength(20);
        builder.Property(e => e.SstRegistrationNo).HasMaxLength(50);
        builder.Property(e => e.DateSstVerified);

        builder
            .HasIndex(e => e.SupplierCode)
            .IsUnique()
            .HasDatabaseName("IX_ERP_SUPPLIERS_SUPPLIER_CODE")
            .HasFilter("[IS_DELETED] = 0");

        builder.HasIndex(e => e.SupplierName).HasDatabaseName("IX_ERP_SUPPLIERS_SUPPLIER_NAME");

        builder.HasIndex(e => e.Status).HasDatabaseName("IX_ERP_SUPPLIERS_STATUS");
    }
}
