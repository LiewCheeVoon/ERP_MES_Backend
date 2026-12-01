using ErpMes.Domain.Erp.Suppliers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Erp;

internal sealed class SupplierCertificationConfiguration
    : AuditableEntityConfiguration<SupplierCertification>
{
    protected override void ConfigureEntity(EntityTypeBuilder<SupplierCertification> builder)
    {
        builder.ToTable("ERP_SUPPLIER_CERTIFICATIONS");

        builder.Property(e => e.FscLicenseNo).HasMaxLength(50);
        builder.Property(e => e.FscCocNo).HasMaxLength(50);
        builder.Property(e => e.CertExpiryDate);
        builder.Property(e => e.CertType).IsRequired().HasMaxLength(50).HasDefaultValue("FSC");

        builder
            .HasOne(e => e.Supplier)
            .WithMany(supplier => supplier.Certifications)
            .HasForeignKey(e => e.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => e.SupplierId)
            .HasDatabaseName("IX_ERP_SUPPLIER_CERTIFICATIONS_SUPPLIER_ID");
    }
}
