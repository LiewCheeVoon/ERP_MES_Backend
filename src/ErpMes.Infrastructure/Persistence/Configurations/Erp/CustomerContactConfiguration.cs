using ErpMes.Domain.Erp.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Erp;

internal sealed class CustomerContactConfiguration : AuditableEntityConfiguration<CustomerContact>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CustomerContact> builder)
    {
        builder.ToTable("ERP_CUSTOMER_CONTACTS");

        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Position).HasMaxLength(100);
        builder.Property(e => e.Mobile).HasMaxLength(50);
        builder.Property(e => e.Email).HasMaxLength(256);
        builder.Property(e => e.Remarks).HasMaxLength(500);

        builder
            .HasOne(e => e.Customer)
            .WithMany(customer => customer.Contacts)
            .HasForeignKey(e => e.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => e.CustomerId)
            .HasDatabaseName("IX_ERP_CUSTOMER_CONTACTS_CUSTOMER_ID");
    }
}
