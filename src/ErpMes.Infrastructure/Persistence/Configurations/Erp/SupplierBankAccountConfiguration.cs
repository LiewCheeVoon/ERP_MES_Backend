using ErpMes.Domain.Erp.Suppliers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Erp;

internal sealed class SupplierBankAccountConfiguration
    : AuditableEntityConfiguration<SupplierBankAccount>
{
    protected override void ConfigureEntity(EntityTypeBuilder<SupplierBankAccount> builder)
    {
        builder.ToTable("ERP_SUPPLIER_BANK_ACCOUNTS");

        builder.Property(e => e.AccountNo).IsRequired().HasMaxLength(50);
        builder.Property(e => e.AccountName).IsRequired().HasMaxLength(200);
        builder.Property(e => e.BankName).HasMaxLength(100);

        builder
            .HasOne(e => e.Supplier)
            .WithMany(supplier => supplier.BankAccounts)
            .HasForeignKey(e => e.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => e.SupplierId)
            .HasDatabaseName("IX_ERP_SUPPLIER_BANK_ACCOUNTS_SUPPLIER_ID");
    }
}
