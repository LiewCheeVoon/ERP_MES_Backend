using ErpMes.Domain.Erp.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Erp;

internal sealed class CustomerBranchConfiguration : AuditableEntityConfiguration<CustomerBranch>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CustomerBranch> builder)
    {
        builder.ToTable("ERP_CUSTOMER_BRANCHES");

        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Address).HasMaxLength(300);
        builder.Property(e => e.City).HasMaxLength(100);
        builder.Property(e => e.Postcode).HasMaxLength(20);
        builder.Property(e => e.State).HasMaxLength(100);
        builder.Property(e => e.OfficeNumber).HasMaxLength(50);
        builder.Property(e => e.ContactPerson).HasMaxLength(100);
        builder.Property(e => e.ContactNumber).HasMaxLength(50);
        builder.Property(e => e.Remarks).HasMaxLength(500);

        builder
            .HasOne(e => e.Customer)
            .WithMany(customer => customer.Branches)
            .HasForeignKey(e => e.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => e.CustomerId)
            .HasDatabaseName("IX_ERP_CUSTOMER_BRANCHES_CUSTOMER_ID");
    }
}
