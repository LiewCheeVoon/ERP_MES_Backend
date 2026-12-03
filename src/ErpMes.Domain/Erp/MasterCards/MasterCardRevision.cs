using ErpMes.Domain.Common;

namespace ErpMes.Domain.Erp.MasterCards;

/// <summary>
/// One version of a master card's product specification, process requirements, and artwork.
/// Only the latest revision is editable; creating a new revision copies the previous one.
/// </summary>
public sealed class MasterCardRevision : BaseAuditableEntity
{
    public int MasterCardId { get; set; }
    public MasterCard MasterCard { get; set; } = null!;

    public int Version { get; set; }

    // General
    public string Model { get; set; } = string.Empty;
    public string? PartCode { get; set; }
    public int? BoxTypeId { get; set; }
    public BoxType? BoxType { get; set; }
    public int UomId { get; set; }
    public Uom Uom { get; set; } = null!;
    public string? BoardQuality { get; set; }
    public string? FluteType { get; set; }
    public bool? Fsc { get; set; }
    public string? HsCode { get; set; }
    public string? TaxCode { get; set; }

    // Process requirements
    public decimal? Length { get; set; }
    public decimal? Width { get; set; }
    public decimal? Height { get; set; }
    public string? SheetSize { get; set; }
    public decimal? ScoringLengthwise { get; set; }
    public decimal? BlankLength { get; set; }
    public decimal? Cut { get; set; }
    public decimal? CdTrim { get; set; }
    public decimal? ActualLength { get; set; }
    public decimal? ScoringWidthwise { get; set; }
    public decimal? CrOut { get; set; }
    public decimal? Trim { get; set; }
    public decimal? ActualWidth { get; set; }
    public decimal? PaperWidth { get; set; }
    public decimal? PaperTrim { get; set; }
    public decimal? Joint { get; set; }
    public string? JointType { get; set; }
    public int? NumberOfPrintingColor { get; set; }
    public string? Colour1 { get; set; }
    public string? Colour2 { get; set; }
    public string? Colour3 { get; set; }
    public string? Colour4 { get; set; }
    public string? Colour5 { get; set; }
    public string? Remarks { get; set; }
    public string? DcRequirements { get; set; }
    public string? JointRequirements { get; set; }
    public string? AssemblyRequirements { get; set; }
    public string? DeliveryRequirements { get; set; }
    public string? ShippingRequirements { get; set; }

    // Artwork (a single image per revision)
    public string? ArtworkFileName { get; set; }
    public string? ArtworkContentType { get; set; }
    public byte[]? ArtworkData { get; set; }
    public long ArtworkSizeBytes { get; set; }

    // Approval metadata (deferred; no workflow yet)
    public DateTime? ApprovedAtUtc { get; set; }
    public string? ApprovedBy { get; set; }

    /// <summary>
    /// Changed on every write and compared on update, so a stale edit is rejected with a
    /// conflict instead of silently overwriting a newer revision.
    /// </summary>
    public string ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>
    /// SQL Server <c>rowversion</c> used by EF Core as the database-level optimistic
    /// concurrency token, so simultaneous writes are rejected even when the friendly
    /// <see cref="ConcurrencyStamp"/> check is bypassed.
    /// </summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<MasterCardProcessStep> Steps { get; set; } =
        new List<MasterCardProcessStep>();
}
