using ErpMes.Domain.Erp.Suppliers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Erp;

internal sealed class SupplierContactConfiguration : AuditableEntityConfiguration<SupplierContact>
{
    protected override void ConfigureEntity(EntityTypeBuilder<SupplierContact> builder)
    {
        builder.ToTable("ERP_SUPPLIER_CONTACTS");

        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Position).HasMaxLength(100);
        builder.Property(e => e.Mobile).HasMaxLength(50);
        builder.Property(e => e.Email).HasMaxLength(256);
        builder.Property(e => e.Remarks).HasMaxLength(500);

        builder
            .HasOne(e => e.Supplier)
            .WithMany(supplier => supplier.Contacts)
            .HasForeignKey(e => e.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => e.SupplierId)
            .HasDatabaseName("IX_ERP_SUPPLIER_CONTACTS_SUPPLIER_ID");
    }
}
