namespace ErpMes.Application.Erp.MasterCards.Models;

public sealed class MasterCardListRequest
{
    public string? Search { get; init; }
    public bool? IsActive { get; init; }
    public string? SortBy { get; init; }
    public bool SortDescending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record MasterCardListItemDto(
    int Id,
    string MasterCardCode,
    string Model,
    string? Dimension,
    string? BoxTypeCode,
    string? BoxTypeName,
    int? NoOfColour,
    string? PartCode,
    int Version,
    DateOnly VersionDate,
    string? UpdatedBy,
    bool IsActive
);

public sealed class MasterCardDto
{
    public int Id { get; init; }
    public string MasterCardCode { get; init; } = string.Empty;
    public int CustomerId { get; init; }
    public string CustomerCode { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public int LatestVersion { get; init; }
    public DateOnly CreatedDate { get; init; }
    public MasterCardRevisionDto LatestRevision { get; init; } = new();
    public IReadOnlyList<MasterCardRevisionSummaryDto> Revisions { get; init; } = [];
}

public sealed record MasterCardRevisionSummaryDto(
    int Version,
    DateOnly EntryDate,
    string? EntryBy,
    DateTime? ApprovedAtUtc,
    string? ApprovedBy
);

public sealed class MasterCardRevisionDto
{
    public int Id { get; init; }
    public int MasterCardId { get; init; }
    public int Version { get; init; }

    public string Model { get; init; } = string.Empty;
    public string? PartCode { get; init; }
    public int? BoxTypeId { get; init; }
    public string? BoxTypeCode { get; init; }
    public string? BoxTypeName { get; init; }
    public int UomId { get; init; }
    public string UomCode { get; init; } = string.Empty;
    public string? BoardQuality { get; init; }
    public string? FluteType { get; init; }
    public bool? Fsc { get; init; }
    public string? HsCode { get; init; }
    public string? TaxCode { get; init; }

    public decimal? Length { get; init; }
    public decimal? Width { get; init; }
    public decimal? Height { get; init; }
    public string? SheetSize { get; init; }
    public decimal? ScoringLengthwise { get; init; }
    public decimal? BlankLength { get; init; }
    public decimal? Cut { get; init; }
    public decimal? CdTrim { get; init; }
    public decimal? ActualLength { get; init; }
    public decimal? ScoringWidthwise { get; init; }
    public decimal? CrOut { get; init; }
    public decimal? Trim { get; init; }
    public decimal? ActualWidth { get; init; }
    public decimal? PaperWidth { get; init; }
    public decimal? PaperTrim { get; init; }
    public decimal? Joint { get; init; }
    public string? JointType { get; init; }
    public int? NumberOfPrintingColor { get; init; }
    public string? Colour1 { get; init; }
    public string? Colour2 { get; init; }
    public string? Colour3 { get; init; }
    public string? Colour4 { get; init; }
    public string? Colour5 { get; init; }
    public string? Remarks { get; init; }
    public string? DcRequirements { get; init; }
    public string? JointRequirements { get; init; }
    public string? AssemblyRequirements { get; init; }
    public string? DeliveryRequirements { get; init; }
    public string? ShippingRequirements { get; init; }

    public bool HasArtwork { get; init; }
    public string? ArtworkFileName { get; init; }

    public DateOnly EntryDate { get; init; }
    public string? EntryBy { get; init; }
    public DateTime? ApprovedAtUtc { get; init; }
    public string? ApprovedBy { get; init; }

    /// <summary>Changed on every write; send back on update to reject stale edits.</summary>
    public string? ConcurrencyStamp { get; init; }

    public IReadOnlyList<MasterCardProcessStepDto> Steps { get; init; } = [];
}

public sealed record MasterCardProcessStepDto(
    int ProcessId,
    string ProcessCode,
    string ProcessName,
    decimal ProductionUnits,
    decimal TimeRequiredMin,
    string? OperatorNames,
    int SortOrder
);

public sealed record BoxTypeDto(int Id, string Code, string Name);

public sealed record UomDto(int Id, string Code);

public sealed class MasterCardLookupsDto
{
    public IReadOnlyList<BoxTypeDto> BoxTypes { get; init; } = [];
    public IReadOnlyList<UomDto> Uoms { get; init; } = [];
}

public sealed class AddBoxTypeRequest
{
    public string? Code { get; init; }
    public string? Name { get; init; }
}

public sealed class AddUomRequest
{
    public string? Code { get; init; }
}

/// <summary>
/// Fields shared by the create and update requests. The process flow is submitted as an
/// ordered list of process ids; the server snapshots each process at assignment time.
/// </summary>
public abstract class MasterCardWriteRequest
{
    public string Model { get; init; } = string.Empty;
    public string? PartCode { get; init; }
    public int? BoxTypeId { get; init; }
    public int? UomId { get; init; }
    public string? BoardQuality { get; init; }
    public string? FluteType { get; init; }
    public bool? Fsc { get; init; }
    public string? HsCode { get; init; }
    public string? TaxCode { get; init; }

    public decimal? Length { get; init; }
    public decimal? Width { get; init; }
    public decimal? Height { get; init; }
    public string? SheetSize { get; init; }
    public decimal? ScoringLengthwise { get; init; }
    public decimal? BlankLength { get; init; }
    public decimal? Cut { get; init; }
    public decimal? CdTrim { get; init; }
    public decimal? ActualLength { get; init; }
    public decimal? ScoringWidthwise { get; init; }
    public decimal? CrOut { get; init; }
    public decimal? Trim { get; init; }
    public decimal? ActualWidth { get; init; }
    public decimal? PaperWidth { get; init; }
    public decimal? PaperTrim { get; init; }
    public decimal? Joint { get; init; }
    public string? JointType { get; init; }
    public int? NumberOfPrintingColor { get; init; }
    public string? Colour1 { get; init; }
    public string? Colour2 { get; init; }
    public string? Colour3 { get; init; }
    public string? Colour4 { get; init; }
    public string? Colour5 { get; init; }
    public string? Remarks { get; init; }
    public string? DcRequirements { get; init; }
    public string? JointRequirements { get; init; }
    public string? AssemblyRequirements { get; init; }
    public string? DeliveryRequirements { get; init; }
    public string? ShippingRequirements { get; init; }

    public bool IsActive { get; init; } = true;

    public IReadOnlyList<int>? ProcessIds { get; init; }
}

public sealed class CreateMasterCardRequest : MasterCardWriteRequest
{
    public string MasterCardCode { get; init; } = string.Empty;
}

public sealed class UpdateMasterCardRequest : MasterCardWriteRequest
{
    /// <summary>Concurrency stamp of the latest revision, to reject stale edits.</summary>
    public string? ConcurrencyStamp { get; init; }
}

public sealed class MasterCardPriceDto
{
    public int Id { get; init; }
    public string PackageCode { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
    public decimal PackagePrice { get; init; }
    public string? Remarks { get; init; }
    public string CurrencyCode { get; init; } = "MYR";
    public string? ModifiedBy { get; init; }
    public DateOnly? ModifiedDate { get; init; }
}

public sealed class MasterCardPriceRequest
{
    public int? Id { get; init; }
    public string? PackageCode { get; init; }
    public decimal Quantity { get; init; }
    public decimal PackagePrice { get; init; }
    public string? Remarks { get; init; }
}

public sealed class UpdatePricesRequest
{
    public IReadOnlyList<MasterCardPriceRequest>? Prices { get; init; }
}

public sealed record MasterCardPriceHistoryDto(
    string PackageCode,
    decimal Quantity,
    decimal PackagePrice,
    string? Remarks,
    string CurrencyCode,
    string ChangeType,
    string? ChangedBy,
    DateTime ChangedAtUtc
);

public sealed class MasterCardArtworkDto
{
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = string.Empty;
    public byte[] Content { get; init; } = [];
}

public sealed class MasterCardExportDto
{
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = "application/pdf";
    public byte[] Content { get; init; } = [];
}
