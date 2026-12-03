using ErpMes.Domain.Erp.MasterCards;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMes.Infrastructure.Persistence.Configurations.Erp;

internal sealed class MasterCardRevisionConfiguration : AuditableEntityConfiguration<MasterCardRevision>
{
    protected override void ConfigureEntity(EntityTypeBuilder<MasterCardRevision> builder)
    {
        builder.ToTable("ERP_MASTER_CARD_REVISIONS");

        builder.Property(e => e.Version).IsRequired();

        builder.Property(e => e.Model).IsRequired().HasMaxLength(200);
        builder.Property(e => e.PartCode).HasMaxLength(50);
        builder.Property(e => e.BoardQuality).HasMaxLength(200);
        builder.Property(e => e.FluteType).HasMaxLength(50);
        builder.Property(e => e.HsCode).HasMaxLength(50);
        builder.Property(e => e.TaxCode).HasMaxLength(50);

        builder.Property(e => e.SheetSize).HasMaxLength(100);
        builder.Property(e => e.JointType).HasMaxLength(20);

        builder.Property(e => e.Colour1).HasMaxLength(100);
        builder.Property(e => e.Colour2).HasMaxLength(100);
        builder.Property(e => e.Colour3).HasMaxLength(100);
        builder.Property(e => e.Colour4).HasMaxLength(100);
        builder.Property(e => e.Colour5).HasMaxLength(100);

        builder.Property(e => e.Remarks).HasMaxLength(1000);
        builder.Property(e => e.DcRequirements).HasMaxLength(1000);
        builder.Property(e => e.JointRequirements).HasMaxLength(1000);
        builder.Property(e => e.AssemblyRequirements).HasMaxLength(1000);
        builder.Property(e => e.DeliveryRequirements).HasMaxLength(1000);
        builder.Property(e => e.ShippingRequirements).HasMaxLength(1000);

        Decimal(builder.Property(e => e.Length));
        Decimal(builder.Property(e => e.Width));
        Decimal(builder.Property(e => e.Height));
        Decimal(builder.Property(e => e.ScoringLengthwise));
        Decimal(builder.Property(e => e.BlankLength));
        Decimal(builder.Property(e => e.Cut));
        Decimal(builder.Property(e => e.CdTrim));
        Decimal(builder.Property(e => e.ActualLength));
        Decimal(builder.Property(e => e.ScoringWidthwise));
        Decimal(builder.Property(e => e.CrOut));
        Decimal(builder.Property(e => e.Trim));
        Decimal(builder.Property(e => e.ActualWidth));
        Decimal(builder.Property(e => e.PaperWidth));
        Decimal(builder.Property(e => e.PaperTrim));
        Decimal(builder.Property(e => e.Joint));

        builder.Property(e => e.NumberOfPrintingColor);

        builder.Property(e => e.ArtworkFileName).HasMaxLength(255);
        builder.Property(e => e.ArtworkContentType).HasMaxLength(100);
        builder.Property(e => e.ArtworkData);
        builder.Property(e => e.ArtworkSizeBytes);

        builder.Property(e => e.ApprovedAtUtc);
        builder.Property(e => e.ApprovedBy).HasMaxLength(200);

        builder.Property(e => e.ConcurrencyStamp).IsRequired().HasMaxLength(32);
        builder.Property(e => e.RowVersion).IsRowVersion();

        builder
            .HasOne(e => e.MasterCard)
            .WithMany(card => card.Revisions)
            .HasForeignKey(e => e.MasterCardId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(e => e.BoxType)
            .WithMany()
            .HasForeignKey(e => e.BoxTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(e => e.Uom)
            .WithMany()
            .HasForeignKey(e => e.UomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasIndex(e => new { e.MasterCardId, e.Version })
            .IsUnique()
            .HasDatabaseName("UX_ERP_MASTER_CARD_REVISIONS_CARD_VERSION")
            .HasFilter("[IS_DELETED] = 0");

        builder
            .HasIndex(e => e.MasterCardId)
            .HasDatabaseName("IX_ERP_MASTER_CARD_REVISIONS_MASTER_CARD_ID");
    }

    private static void Decimal(PropertyBuilder<decimal?> property) =>
        property.HasPrecision(18, 3);
}
