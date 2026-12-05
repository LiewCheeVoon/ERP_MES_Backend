using System.Globalization;
using System.Text.RegularExpressions;
using ErpMes.Application.Common.Abstractions;
using ErpMes.Application.Common.Exceptions;
using ErpMes.Application.Common.Interfaces;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.MasterCards.Models;
using ErpMes.Domain.Erp.MasterCards;
using ErpMes.Domain.Mes.Processes;
using Microsoft.EntityFrameworkCore;
using static ErpMes.Application.Common.Validation.InputValidation;

namespace ErpMes.Application.Erp.MasterCards;

public sealed class MasterCardService(IErpMesDbContext context) : IMasterCardService, IScopedService
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;
    private const int MaxArtworkBytes = 5 * 1024 * 1024;

    private static readonly string[] JointTypes = ["Glued", "Stitch"];

    private static readonly string[] AllowedArtworkContentTypes =
    [
        "image/jpeg",
        "image/png",
        "image/webp",
        "image/gif",
    ];

    private static readonly Regex MasterCardCodePattern = new(
        "^[A-Z0-9][A-Z0-9\\-_/]*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    private static readonly Regex LookupCodePattern = new(
        "^[A-Z0-9][A-Z0-9\\-_/]*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    private static readonly Regex PackageCodePattern = new(
        "^[A-Z0-9][A-Z0-9\\-_/]*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    public async Task<PagedResult<MasterCardListItemDto>> GetMasterCardsAsync(
        int customerId,
        MasterCardListRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var page = Math.Max(1, request.Page);
        var pageSize =
            request.PageSize <= 0 ? DefaultPageSize : Math.Min(request.PageSize, MaxPageSize);

        IQueryable<MasterCardRow> query = context
            .MasterCards.AsNoTracking()
            .Where(card => card.CustomerId == customerId)
            .Select(card => new MasterCardRow
            {
                Card = card,
                Revision = card
                    .Revisions.OrderByDescending(revision => revision.Version)
                    .ThenByDescending(revision => revision.Id)
                    .FirstOrDefault()!,
            })
            .Where(row => row.Revision != null);

        if (request.IsActive is { } active)
        {
            query = query.Where(row => row.Card.IsActive == active);
        }

        var search = request.Search?.Trim();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(row =>
                row.Card.MasterCardCode.Contains(search)
                || row.Revision.Model.Contains(search)
                || (row.Revision.PartCode != null && row.Revision.PartCode.Contains(search))
            );
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var rows = await ApplySort(query, request)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(row => new
            {
                row.Card.Id,
                row.Card.MasterCardCode,
                row.Card.IsActive,
                row.Revision.Model,
                row.Revision.PartCode,
                row.Revision.Length,
                row.Revision.Width,
                row.Revision.Height,
                row.Revision.NumberOfPrintingColor,
                BoxTypeCode = row.Revision.BoxType == null ? null : row.Revision.BoxType.Code,
                BoxTypeName = row.Revision.BoxType == null ? null : row.Revision.BoxType.Name,
                row.Revision.Version,
                row.Revision.CreatedAtUtc,
                row.Revision.UpdatedBy,
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(row => new MasterCardListItemDto(
                row.Id,
                row.MasterCardCode,
                row.Model,
                FormatDimension(row.Length, row.Width, row.Height),
                row.BoxTypeCode,
                row.BoxTypeName,
                row.NumberOfPrintingColor,
                row.PartCode,
                row.Version,
                DateOnly.FromDateTime(row.CreatedAtUtc),
                row.UpdatedBy,
                row.IsActive
            ))
            .ToList();

        return new PagedResult<MasterCardListItemDto>(items, page, pageSize, totalCount);
    }

    public async Task<MasterCardDto> GetMasterCardAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        var card = await context
            .MasterCards.AsNoTracking()
            .Include(item => item.Customer)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (card is null)
        {
            throw new NotFoundException($"Master card {id} was not found.");
        }

        var summaries = await context
            .MasterCardRevisions.AsNoTracking()
            .Where(revision => revision.MasterCardId == id)
            .OrderByDescending(revision => revision.Version)
            .Select(revision => new
            {
                revision.Version,
                revision.CreatedAtUtc,
                revision.CreatedBy,
                revision.ApprovedAtUtc,
                revision.ApprovedBy,
            })
            .ToListAsync(cancellationToken);

        var latest = await LoadRevisionDtoAsync(id, null, cancellationToken);

        return new MasterCardDto
        {
            Id = card.Id,
            MasterCardCode = card.MasterCardCode,
            CustomerId = card.CustomerId,
            CustomerCode = card.Customer.CustomerCode,
            CustomerName = card.Customer.CustomerName,
            IsActive = card.IsActive,
            LatestVersion = summaries.Count > 0 ? summaries[0].Version : 0,
            CreatedDate = DateOnly.FromDateTime(card.CreatedAtUtc),
            LatestRevision = latest ?? new MasterCardRevisionDto(),
            Revisions = summaries
                .Select(item => new MasterCardRevisionSummaryDto(
                    item.Version,
                    DateOnly.FromDateTime(item.CreatedAtUtc),
                    item.CreatedBy,
                    item.ApprovedAtUtc,
                    item.ApprovedBy
                ))
                .ToList(),
        };
    }

    public async Task<MasterCardRevisionDto> GetRevisionAsync(
        int masterCardId,
        int version,
        CancellationToken cancellationToken = default
    )
    {
        var revision = await LoadRevisionDtoAsync(masterCardId, version, cancellationToken);

        if (revision is null)
        {
            throw new NotFoundException($"Master card {masterCardId} version {version} was not found.");
        }

        return revision;
    }

    public async Task<MasterCardDto> CreateMasterCardAsync(
        int customerId,
        CreateMasterCardRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var customerExists = await context.Customers.AnyAsync(
            item => item.Id == customerId,
            cancellationToken
        );

        if (!customerExists)
        {
            throw new ValidationException($"Customer {customerId} does not exist.");
        }

        var card = new MasterCard
        {
            MasterCardCode = NormalizeCode(request.MasterCardCode),
            CustomerId = customerId,
            IsActive = request.IsActive,
        };

        await EnsureCodeAvailableAsync(card.MasterCardCode, null, cancellationToken);

        var uomId = await ResolveUomIdAsync(request.UomId, cancellationToken);
        var boxTypeId = await ResolveBoxTypeIdAsync(request.BoxTypeId, cancellationToken);
        var processes = await ResolveProcessesAsync(request.ProcessIds, cancellationToken);

        var revision = new MasterCardRevision { Version = 1 };
        ApplyScalars(revision, request, uomId, boxTypeId);
        SyncSteps(revision, processes);

        card.Revisions.Add(revision);
        context.MasterCards.Add(card);
        await context.SaveChangesAsync(cancellationToken);

        return await GetMasterCardAsync(card.Id, cancellationToken);
    }

    public async Task<MasterCardDto> UpdateMasterCardAsync(
        int id,
        UpdateMasterCardRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var card = await LoadCardForUpdateAsync(id, cancellationToken);
        var revision = LatestRevision(card);

        EnforceConcurrency(revision, request.ConcurrencyStamp);

        card.IsActive = request.IsActive;

        var uomId = await ResolveUomIdAsync(request.UomId, cancellationToken);
        var boxTypeId = await ResolveBoxTypeIdAsync(request.BoxTypeId, cancellationToken);
        var processes = await ResolveProcessesAsync(request.ProcessIds, cancellationToken);

        ApplyScalars(revision, request, uomId, boxTypeId);
        SyncSteps(revision, processes);

        await SaveWithConcurrencyAsync(cancellationToken);

        return await GetMasterCardAsync(id, cancellationToken);
    }

    public async Task<MasterCardRevisionDto> CreateRevisionAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        var card = await LoadCardForUpdateAsync(id, cancellationToken);
        var latest = LatestRevision(card);

        var next = new MasterCardRevision { Version = latest.Version + 1 };
        CopyRevision(latest, next);

        foreach (var step in latest.Steps.OrderBy(item => item.SortOrder).ThenBy(item => item.Id))
        {
            next.Steps.Add(
                new MasterCardProcessStep
                {
                    ProcessId = step.ProcessId,
                    SortOrder = step.SortOrder,
                    ProcessCode = step.ProcessCode,
                    ProcessName = step.ProcessName,
                    ProductionUnits = step.ProductionUnits,
                    TimeRequiredMin = step.TimeRequiredMin,
                    OperatorNames = step.OperatorNames,
                }
            );
        }

        card.Revisions.Add(next);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException(
                "A revision was created by another user at the same time. Refresh and retry."
            );
        }

        return await LoadRevisionDtoAsync(id, next.Version, cancellationToken)
            ?? throw new NotFoundException($"Master card {id} revision was not found after creation.");
    }

    public async Task DeleteMasterCardAsync(int id, CancellationToken cancellationToken = default)
    {
        var card = await LoadCardForUpdateAsync(id, cancellationToken);

        foreach (var revision in card.Revisions.ToList())
        {
            foreach (var step in revision.Steps.ToList())
            {
                context.MasterCardProcessSteps.Remove(step);
                revision.Steps.Remove(step);
            }

            context.MasterCardRevisions.Remove(revision);
            card.Revisions.Remove(revision);
        }

        foreach (var price in card.Prices.ToList())
        {
            context.MasterCardPrices.Remove(price);
            card.Prices.Remove(price);
        }

        var histories = await context
            .MasterCardPriceHistories.Where(item => item.MasterCardId == id)
            .ToListAsync(cancellationToken);

        foreach (var history in histories)
        {
            context.MasterCardPriceHistories.Remove(history);
        }

        context.MasterCards.Remove(card);

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<MasterCardLookupsDto> GetLookupsAsync(
        CancellationToken cancellationToken = default
    )
    {
        var boxTypes = await context
            .BoxTypes.AsNoTracking()
            .OrderBy(item => item.Code)
            .Select(item => new { item.Id, item.Code, item.Name })
            .ToListAsync(cancellationToken);

        var uoms = await context
            .Uoms.AsNoTracking()
            .OrderBy(item => item.Code)
            .Select(item => new { item.Id, item.Code })
            .ToListAsync(cancellationToken);

        return new MasterCardLookupsDto
        {
            BoxTypes = boxTypes.Select(item => new BoxTypeDto(item.Id, item.Code, item.Name)).ToList(),
            Uoms = uoms.Select(item => new UomDto(item.Id, item.Code)).ToList(),
        };
    }

    public async Task<BoxTypeDto> AddBoxTypeAsync(
        AddBoxTypeRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var code = NormalizeLookupCode(request.Code, "Box type code", 20);
        var name = RequireText(request.Name, "Box type name", 200);

        if (await context.BoxTypes.AnyAsync(item => item.Code == code, cancellationToken))
        {
            throw new ConflictException($"Box type '{code}' already exists.");
        }

        var entity = new BoxType { Code = code, Name = name };

        context.BoxTypes.Add(entity);
        await context.SaveChangesAsync(cancellationToken);

        return new BoxTypeDto(entity.Id, entity.Code, entity.Name);
    }

    public async Task<UomDto> AddUomAsync(AddUomRequest request, CancellationToken cancellationToken = default)
    {
        var code = NormalizeLookupCode(request.Code, "UOM code", 20);

        if (await context.Uoms.AnyAsync(item => item.Code == code, cancellationToken))
        {
            throw new ConflictException($"UOM '{code}' already exists.");
        }

        var entity = new Uom { Code = code };

        context.Uoms.Add(entity);
        await context.SaveChangesAsync(cancellationToken);

        return new UomDto(entity.Id, entity.Code);
    }

    public async Task<BoxTypeDto> GetBoxTypeAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        var boxType = await context
            .BoxTypes.AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new BoxTypeDto(item.Id, item.Code, item.Name))
            .FirstOrDefaultAsync(cancellationToken);

        return boxType ?? throw new NotFoundException($"Box type {id} was not found.");
    }

    public async Task<UomDto> GetUomAsync(int id, CancellationToken cancellationToken = default)
    {
        var uom = await context
            .Uoms.AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new UomDto(item.Id, item.Code))
            .FirstOrDefaultAsync(cancellationToken);

        return uom ?? throw new NotFoundException($"UOM {id} was not found.");
    }

    public async Task<IReadOnlyList<MasterCardPriceDto>> GetPricesAsync(
        int masterCardId,
        CancellationToken cancellationToken = default
    )
    {
        await EnsureCardExistsAsync(masterCardId, cancellationToken);

        var rows = await context
            .MasterCardPrices.AsNoTracking()
            .Where(item => item.MasterCardId == masterCardId)
            .OrderBy(item => item.PackageCode)
            .ThenBy(item => item.Quantity)
            .ThenBy(item => item.Id)
            .Select(item => new
            {
                item.Id,
                item.PackageCode,
                item.Quantity,
                item.PackagePrice,
                item.Remarks,
                item.CurrencyCode,
                item.UpdatedBy,
                item.UpdatedAtUtc,
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(item => new MasterCardPriceDto
            {
                Id = item.Id,
                PackageCode = item.PackageCode,
                Quantity = item.Quantity,
                PackagePrice = item.PackagePrice,
                Remarks = item.Remarks,
                CurrencyCode = item.CurrencyCode,
                ModifiedBy = item.UpdatedBy,
                ModifiedDate = item.UpdatedAtUtc is null
                    ? null
                    : DateOnly.FromDateTime(item.UpdatedAtUtc.Value),
            })
            .ToList();
    }

    public async Task<IReadOnlyList<MasterCardPriceDto>> UpdatePricesAsync(
        int masterCardId,
        UpdatePricesRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var card = await context
            .MasterCards.Include(item => item.Prices)
            .FirstOrDefaultAsync(item => item.Id == masterCardId, cancellationToken);

        if (card is null)
        {
            throw new NotFoundException($"Master card {masterCardId} was not found.");
        }

        var currency = await context
            .Customers.Where(item => item.Id == card.CustomerId)
            .Select(item => item.CurrencyCode)
            .FirstOrDefaultAsync(cancellationToken) ?? "MYR";

        var normalized = NormalizePrices(request.Prices);
        var existing = card.Prices.ToDictionary(item => item.Id);
        var originalPairs = card.Prices
            .Select(item => (item.Id, item.PackageCode, item.Quantity))
            .ToList();

        var retainedIds = new HashSet<int>();
        var history = new List<MasterCardPriceHistory>();

        foreach (var item in normalized)
        {
            if (item.Id is { } id && id > 0)
            {
                if (!existing.TryGetValue(id, out var priceRow))
                {
                    throw new ValidationException($"Price {id} does not belong to this master card.");
                }

                if (
                    priceRow.PackageCode != item.Code
                    || priceRow.Quantity != item.Quantity
                )
                {
                    if (originalPairs.Any(pair =>
                        pair.Id != id && pair.PackageCode == item.Code && pair.Quantity == item.Quantity))
                    {
                        throw new ConflictException(
                            $"A price for '{item.Code}' x {Format(item.Quantity)} already exists."
                        );
                    }
                }

                history.Add(BuildHistory(card, priceRow, PriceChangeType.Updated, currency));
                priceRow.PackageCode = item.Code;
                priceRow.Quantity = item.Quantity;
                priceRow.PackagePrice = item.Price;
                priceRow.Remarks = item.Remarks;
                priceRow.CurrencyCode = currency;

                retainedIds.Add(id);
            }
            else
            {
                if (originalPairs.Any(pair =>
                    pair.PackageCode == item.Code && pair.Quantity == item.Quantity))
                {
                    throw new ConflictException(
                        $"A price for '{item.Code}' x {Format(item.Quantity)} already exists. Edit the existing row instead."
                    );
                }

                card.Prices.Add(
                    new MasterCardPrice
                    {
                        MasterCardId = masterCardId,
                        PackageCode = item.Code,
                        Quantity = item.Quantity,
                        PackagePrice = item.Price,
                        Remarks = item.Remarks,
                        CurrencyCode = currency,
                    }
                );

                history.Add(
                    new MasterCardPriceHistory
                    {
                        MasterCardId = masterCardId,
                        PackageCode = item.Code,
                        Quantity = item.Quantity,
                        PackagePrice = item.Price,
                        Remarks = item.Remarks,
                        CurrencyCode = currency,
                        ChangeType = PriceChangeType.Created,
                    }
                );
            }
        }

        foreach (var priceRow in existing.Values.Where(item => !retainedIds.Contains(item.Id)))
        {
            history.Add(BuildHistory(card, priceRow, PriceChangeType.Deleted, currency));
            context.MasterCardPrices.Remove(priceRow);
            card.Prices.Remove(priceRow);
        }

        if (history.Count > 0)
        {
            context.MasterCardPriceHistories.AddRange(history);
        }

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("A price for that package code and quantity already exists.");
        }

        return await GetPricesAsync(masterCardId, cancellationToken);
    }

    public async Task<IReadOnlyList<MasterCardPriceHistoryDto>> GetPriceHistoryAsync(
        int masterCardId,
        CancellationToken cancellationToken = default
    )
    {
        await EnsureCardExistsAsync(masterCardId, cancellationToken);

        var rows = await context
            .MasterCardPriceHistories.AsNoTracking()
            .Where(item => item.MasterCardId == masterCardId)
            .OrderByDescending(item => item.CreatedAtUtc)
            .ThenByDescending(item => item.Id)
            .Select(item => new
            {
                item.PackageCode,
                item.Quantity,
                item.PackagePrice,
                item.Remarks,
                item.CurrencyCode,
                item.ChangeType,
                item.CreatedBy,
                item.CreatedAtUtc,
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(item => new MasterCardPriceHistoryDto(
                item.PackageCode,
                item.Quantity,
                item.PackagePrice,
                item.Remarks,
                item.CurrencyCode,
                item.ChangeType.ToString(),
                item.CreatedBy,
                item.CreatedAtUtc
            ))
            .ToList();
    }

    public async Task<MasterCardArtworkDto> GetArtworkAsync(
        int masterCardId,
        int version,
        CancellationToken cancellationToken = default
    )
    {
        var revision = await LoadRevisionEntityAsync(masterCardId, version, cancellationToken);

        if (revision is null)
        {
            throw new NotFoundException($"Master card {masterCardId} version {version} was not found.");
        }

        if (revision.ArtworkData is not { Length: > 0 })
        {
            throw new NotFoundException("No artwork has been uploaded for this revision.");
        }

        return new MasterCardArtworkDto
        {
            FileName = revision.ArtworkFileName ?? "artwork",
            ContentType = revision.ArtworkContentType ?? "application/octet-stream",
            Content = revision.ArtworkData,
        };
    }

    public async Task<MasterCardRevisionDto> SetArtworkAsync(
        int masterCardId,
        int version,
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default
    )
    {
        if (!AllowedArtworkContentTypes.Contains(contentType))
        {
            throw new ValidationException("Artwork must be a JPEG, PNG, WebP, or GIF image.");
        }

        var revision = await LoadRevisionEntityAsync(masterCardId, version, cancellationToken);

        if (revision is null)
        {
            throw new NotFoundException($"Master card {masterCardId} version {version} was not found.");
        }

        var hasNewerRevision = await context.MasterCardRevisions.AnyAsync(
            item => item.MasterCardId == masterCardId && item.Version > version,
            cancellationToken
        );

        if (hasNewerRevision)
        {
            throw new ConflictException("Only the latest revision can be modified.");
        }

        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);

        if (buffer.Length == 0)
        {
            throw new ValidationException("Artwork file is empty.");
        }

        if (buffer.Length > MaxArtworkBytes)
        {
            throw new ValidationException("Artwork file cannot exceed 5 MB.");
        }

        var bytes = buffer.ToArray();

        revision.ArtworkFileName = SanitizeFileName(fileName);
        revision.ArtworkContentType = contentType;
        revision.ArtworkData = bytes;
        revision.ArtworkSizeBytes = bytes.Length;
        revision.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await SaveWithConcurrencyAsync(cancellationToken);

        return await LoadRevisionDtoAsync(masterCardId, version, cancellationToken)
            ?? throw new NotFoundException($"Master card {masterCardId} version {version} was not found.");
    }

    public async Task<MasterCardExportDto> ExportAsync(
        int masterCardId,
        int version,
        CancellationToken cancellationToken = default
    )
    {
        var card = await context
            .MasterCards.AsNoTracking()
            .Include(item => item.Customer)
            .FirstOrDefaultAsync(item => item.Id == masterCardId, cancellationToken);

        if (card is null)
        {
            throw new NotFoundException($"Master card {masterCardId} was not found.");
        }

        var revision = await LoadRevisionDtoAsync(masterCardId, version, cancellationToken);

        if (revision is null)
        {
            throw new NotFoundException($"Master card {masterCardId} version {version} was not found.");
        }

        var artwork = await context
            .MasterCardRevisions.AsNoTracking()
            .Where(item => item.MasterCardId == masterCardId && item.Version == version)
            .Select(item => new { item.ArtworkData, item.ArtworkContentType })
            .FirstOrDefaultAsync(cancellationToken);

        return MasterCardPdfExporter.Export(
            revision,
            card.Customer.CustomerCode,
            card.Customer.CustomerName,
            card.MasterCardCode,
            artwork?.ArtworkData,
            artwork?.ArtworkContentType
        );
    }

    // ------------------------------------------------------------------ helpers

    private async Task<MasterCard> LoadCardForUpdateAsync(int id, CancellationToken cancellationToken)
    {
        var card = await context
            .MasterCards.Include(item => item.Revisions)
            .ThenInclude(revision => revision.Steps)
            .Include(item => item.Prices)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (card is null)
        {
            throw new NotFoundException($"Master card {id} was not found.");
        }

        return card;
    }

    private static MasterCardRevision LatestRevision(MasterCard card) =>
        card.Revisions.OrderByDescending(revision => revision.Version)
            .ThenByDescending(revision => revision.Id)
            .FirstOrDefault()
        ?? throw new ValidationException("The master card has no revision.");

    private async Task EnsureCardExistsAsync(int id, CancellationToken cancellationToken)
    {
        if (!await context.MasterCards.AnyAsync(item => item.Id == id, cancellationToken))
        {
            throw new NotFoundException($"Master card {id} was not found.");
        }
    }

    private async Task<MasterCardRevisionDto?> LoadRevisionDtoAsync(
        int masterCardId,
        int? version,
        CancellationToken cancellationToken
    )
    {
        IQueryable<MasterCardRevision> revisionQuery = context
            .MasterCardRevisions.AsNoTracking()
            .Where(item => item.MasterCardId == masterCardId);

        if (version is { } requested)
        {
            revisionQuery = revisionQuery.Where(item => item.Version == requested);
        }
        else
        {
            revisionQuery = revisionQuery
                .OrderByDescending(item => item.Version)
                .ThenByDescending(item => item.Id);
        }

        var row = await revisionQuery
            .Select(item => new
            {
                item.Id,
                item.MasterCardId,
                item.Version,
                item.Model,
                item.PartCode,
                item.BoxTypeId,
                BoxTypeCode = item.BoxType == null ? null : item.BoxType.Code,
                BoxTypeName = item.BoxType == null ? null : item.BoxType.Name,
                item.UomId,
                UomCode = item.Uom.Code,
                item.BoardQuality,
                item.FluteType,
                item.Fsc,
                item.HsCode,
                item.TaxCode,
                item.Length,
                item.Width,
                item.Height,
                item.SheetSize,
                item.ScoringLengthwise,
                item.BlankLength,
                item.Cut,
                item.CdTrim,
                item.ActualLength,
                item.ScoringWidthwise,
                item.CrOut,
                item.Trim,
                item.ActualWidth,
                item.PaperWidth,
                item.PaperTrim,
                item.Joint,
                item.JointType,
                item.NumberOfPrintingColor,
                item.Colour1,
                item.Colour2,
                item.Colour3,
                item.Colour4,
                item.Colour5,
                item.Remarks,
                item.DcRequirements,
                item.JointRequirements,
                item.AssemblyRequirements,
                item.DeliveryRequirements,
                item.ShippingRequirements,
                HasArtwork = item.ArtworkData != null && item.ArtworkData.Length > 0,
                item.ArtworkFileName,
                item.CreatedAtUtc,
                item.CreatedBy,
                item.ApprovedAtUtc,
                item.ApprovedBy,
                item.ConcurrencyStamp,
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        var steps = await context
            .MasterCardProcessSteps.AsNoTracking()
            .Where(item => item.RevisionId == row.Id)
            .OrderBy(item => item.SortOrder)
            .ThenBy(item => item.Id)
            .Select(item => new
            {
                item.ProcessId,
                item.ProcessCode,
                item.ProcessName,
                item.ProductionUnits,
                item.TimeRequiredMin,
                item.OperatorNames,
                item.SortOrder,
            })
            .ToListAsync(cancellationToken);

        return new MasterCardRevisionDto
        {
            Id = row.Id,
            MasterCardId = row.MasterCardId,
            Version = row.Version,
            Model = row.Model,
            PartCode = row.PartCode,
            BoxTypeId = row.BoxTypeId,
            BoxTypeCode = row.BoxTypeCode,
            BoxTypeName = row.BoxTypeName,
            UomId = row.UomId,
            UomCode = row.UomCode,
            BoardQuality = row.BoardQuality,
            FluteType = row.FluteType,
            Fsc = row.Fsc,
            HsCode = row.HsCode,
            TaxCode = row.TaxCode,
            Length = row.Length,
            Width = row.Width,
            Height = row.Height,
            SheetSize = row.SheetSize,
            ScoringLengthwise = row.ScoringLengthwise,
            BlankLength = row.BlankLength,
            Cut = row.Cut,
            CdTrim = row.CdTrim,
            ActualLength = row.ActualLength,
            ScoringWidthwise = row.ScoringWidthwise,
            CrOut = row.CrOut,
            Trim = row.Trim,
            ActualWidth = row.ActualWidth,
            PaperWidth = row.PaperWidth,
            PaperTrim = row.PaperTrim,
            Joint = row.Joint,
            JointType = row.JointType,
            NumberOfPrintingColor = row.NumberOfPrintingColor,
            Colour1 = row.Colour1,
            Colour2 = row.Colour2,
            Colour3 = row.Colour3,
            Colour4 = row.Colour4,
            Colour5 = row.Colour5,
            Remarks = row.Remarks,
            DcRequirements = row.DcRequirements,
            JointRequirements = row.JointRequirements,
            AssemblyRequirements = row.AssemblyRequirements,
            DeliveryRequirements = row.DeliveryRequirements,
            ShippingRequirements = row.ShippingRequirements,
            HasArtwork = row.HasArtwork,
            ArtworkFileName = row.ArtworkFileName,
            EntryDate = DateOnly.FromDateTime(row.CreatedAtUtc),
            EntryBy = row.CreatedBy,
            ApprovedAtUtc = row.ApprovedAtUtc,
            ApprovedBy = row.ApprovedBy,
            ConcurrencyStamp = row.ConcurrencyStamp,
            Steps = steps
                .Select(item => new MasterCardProcessStepDto(
                    item.ProcessId,
                    item.ProcessCode,
                    item.ProcessName,
                    item.ProductionUnits,
                    item.TimeRequiredMin,
                    item.OperatorNames,
                    item.SortOrder
                ))
                .ToList(),
        };
    }

    private async Task<MasterCardRevision?> LoadRevisionEntityAsync(
        int masterCardId,
        int version,
        CancellationToken cancellationToken
    )
    {
        return await context
            .MasterCardRevisions.Include(item => item.Steps)
            .FirstOrDefaultAsync(
                item => item.MasterCardId == masterCardId && item.Version == version,
                cancellationToken
            );
    }

    private async Task<int> ResolveUomIdAsync(int? uomId, CancellationToken cancellationToken)
    {
        if (uomId is > 0)
        {
            if (!await context.Uoms.AnyAsync(item => item.Id == uomId, cancellationToken))
            {
                throw new ValidationException($"UOM {uomId} does not exist.");
            }

            return uomId.Value;
        }

        var millimetre = await context
            .Uoms.Where(item => item.Code == "MM")
            .FirstOrDefaultAsync(cancellationToken);

        if (millimetre is not null)
        {
            return millimetre.Id;
        }

        throw new ValidationException("A unit of measure is required.");
    }

    private async Task<int?> ResolveBoxTypeIdAsync(int? boxTypeId, CancellationToken cancellationToken)
    {
        if (boxTypeId is not > 0)
        {
            return null;
        }

        if (!await context.BoxTypes.AnyAsync(item => item.Id == boxTypeId, cancellationToken))
        {
            throw new ValidationException($"Box type {boxTypeId} does not exist.");
        }

        return boxTypeId.Value;
    }

    private async Task<IReadOnlyList<Process>> ResolveProcessesAsync(
        IReadOnlyList<int>? processIds,
        CancellationToken cancellationToken
    )
    {
        var ids = processIds ?? [];

        if (ids.Count != ids.Distinct().Count())
        {
            throw new ValidationException("The same process cannot appear more than once in a flow.");
        }

        if (ids.Count == 0)
        {
            return [];
        }

        var processes = await context
            .Processes.Include(item => item.Operators)
            .ThenInclude(assignment => assignment.Operator)
            .Where(item => ids.Contains(item.Id))
            .ToListAsync(cancellationToken);

        var lookup = processes.ToDictionary(item => item.Id);

        var missing = ids.Where(processId => !lookup.ContainsKey(processId)).ToList();

        if (missing.Count > 0)
        {
            throw new ValidationException($"Process {string.Join(", ", missing)} does not exist.");
        }

        return ids.Select(processId => lookup[processId]).ToList();
    }

    private static void ApplyScalars(
        MasterCardRevision revision,
        MasterCardWriteRequest request,
        int uomId,
        int? boxTypeId
    )
    {
        revision.Model = RequireText(request.Model, "Model", 200);
        revision.PartCode = OptionalText(request.PartCode, "Part code", 50);
        revision.BoxTypeId = boxTypeId;
        revision.UomId = uomId;
        revision.BoardQuality = OptionalText(request.BoardQuality, "Board quality", 200);
        revision.FluteType = OptionalText(request.FluteType, "Flute type", 50);
        revision.Fsc = request.Fsc;
        revision.HsCode = OptionalText(request.HsCode, "HS code", 50);
        revision.TaxCode = OptionalText(request.TaxCode, "Tax code", 50);

        revision.Length = Dimension(request.Length, "Length");
        revision.Width = Dimension(request.Width, "Width");
        revision.Height = Dimension(request.Height, "Height");
        revision.SheetSize = OptionalText(request.SheetSize, "Sheet size", 100);
        revision.ScoringLengthwise = Dimension(request.ScoringLengthwise, "Scoring lengthwise");
        revision.BlankLength = Dimension(request.BlankLength, "Blank length");
        revision.Cut = Dimension(request.Cut, "Cut");
        revision.CdTrim = Dimension(request.CdTrim, "CD trim");
        revision.ActualLength = Dimension(request.ActualLength, "Actual length");
        revision.ScoringWidthwise = Dimension(request.ScoringWidthwise, "Scoring widthwise");
        revision.CrOut = Dimension(request.CrOut, "CR out");
        revision.Trim = Dimension(request.Trim, "Trim");
        revision.ActualWidth = Dimension(request.ActualWidth, "Actual width");
        revision.PaperWidth = Dimension(request.PaperWidth, "Paper width");
        revision.PaperTrim = Dimension(request.PaperTrim, "Paper trim");
        revision.Joint = Dimension(request.Joint, "Joint");

        revision.JointType = NormalizeChoice(request.JointType, "Joint type", JointTypes, 20);
        revision.NumberOfPrintingColor = OptionalNonNegativeInt(
            request.NumberOfPrintingColor,
            "Number of printing color"
        );

        revision.Colour1 = OptionalText(request.Colour1, "Colour 1", 100);
        revision.Colour2 = OptionalText(request.Colour2, "Colour 2", 100);
        revision.Colour3 = OptionalText(request.Colour3, "Colour 3", 100);
        revision.Colour4 = OptionalText(request.Colour4, "Colour 4", 100);
        revision.Colour5 = OptionalText(request.Colour5, "Colour 5", 100);

        revision.Remarks = OptionalText(request.Remarks, "Remarks", 1000);
        revision.DcRequirements = OptionalText(request.DcRequirements, "DC requirements", 1000);
        revision.JointRequirements = OptionalText(request.JointRequirements, "Joint requirements", 1000);
        revision.AssemblyRequirements = OptionalText(request.AssemblyRequirements, "Assembly requirements", 1000);
        revision.DeliveryRequirements = OptionalText(request.DeliveryRequirements, "Delivery requirements", 1000);
        revision.ShippingRequirements = OptionalText(request.ShippingRequirements, "Shipping requirements", 1000);
    }

    private void SyncSteps(MasterCardRevision revision, IReadOnlyList<Process> processes)
    {
        var existing = revision.Steps.ToDictionary(item => item.ProcessId);
        var retainedIds = new HashSet<int>();

        for (var index = 0; index < processes.Count; index++)
        {
            var process = processes[index];
            var operatorNames = string.Join(
                ", ",
                process
                    .Operators.OrderBy(assignment => assignment.SortOrder)
                    .ThenBy(assignment => assignment.Id)
                    .Select(assignment => assignment.Operator.OperatorName)
            );

            if (existing.TryGetValue(process.Id, out var step))
            {
                step.SortOrder = index;
                step.ProcessCode = process.ProcessCode;
                step.ProcessName = process.ProcessName;
                step.ProductionUnits = process.ProductionUnits;
                step.TimeRequiredMin = process.TimeRequiredMin;
                step.OperatorNames = operatorNames;
                retainedIds.Add(process.Id);
                continue;
            }

            revision.Steps.Add(
                new MasterCardProcessStep
                {
                    ProcessId = process.Id,
                    Process = process,
                    SortOrder = index,
                    ProcessCode = process.ProcessCode,
                    ProcessName = process.ProcessName,
                    ProductionUnits = process.ProductionUnits,
                    TimeRequiredMin = process.TimeRequiredMin,
                    OperatorNames = operatorNames,
                }
            );
        }

        foreach (var step in existing.Values.Where(item => !retainedIds.Contains(item.ProcessId)))
        {
            context.MasterCardProcessSteps.Remove(step);
            revision.Steps.Remove(step);
        }
    }

    private static void CopyRevision(MasterCardRevision source, MasterCardRevision target)
    {
        target.Model = source.Model;
        target.PartCode = source.PartCode;
        target.BoxTypeId = source.BoxTypeId;
        target.UomId = source.UomId;
        target.BoardQuality = source.BoardQuality;
        target.FluteType = source.FluteType;
        target.Fsc = source.Fsc;
        target.HsCode = source.HsCode;
        target.TaxCode = source.TaxCode;
        target.Length = source.Length;
        target.Width = source.Width;
        target.Height = source.Height;
        target.SheetSize = source.SheetSize;
        target.ScoringLengthwise = source.ScoringLengthwise;
        target.BlankLength = source.BlankLength;
        target.Cut = source.Cut;
        target.CdTrim = source.CdTrim;
        target.ActualLength = source.ActualLength;
        target.ScoringWidthwise = source.ScoringWidthwise;
        target.CrOut = source.CrOut;
        target.Trim = source.Trim;
        target.ActualWidth = source.ActualWidth;
        target.PaperWidth = source.PaperWidth;
        target.PaperTrim = source.PaperTrim;
        target.Joint = source.Joint;
        target.JointType = source.JointType;
        target.NumberOfPrintingColor = source.NumberOfPrintingColor;
        target.Colour1 = source.Colour1;
        target.Colour2 = source.Colour2;
        target.Colour3 = source.Colour3;
        target.Colour4 = source.Colour4;
        target.Colour5 = source.Colour5;
        target.Remarks = source.Remarks;
        target.DcRequirements = source.DcRequirements;
        target.JointRequirements = source.JointRequirements;
        target.AssemblyRequirements = source.AssemblyRequirements;
        target.DeliveryRequirements = source.DeliveryRequirements;
        target.ShippingRequirements = source.ShippingRequirements;
        target.ArtworkFileName = source.ArtworkFileName;
        target.ArtworkContentType = source.ArtworkContentType;
        target.ArtworkData = source.ArtworkData;
        target.ArtworkSizeBytes = source.ArtworkSizeBytes;
        target.ApprovedAtUtc = null;
        target.ApprovedBy = null;
        target.ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }

    private static void EnforceConcurrency(MasterCardRevision revision, string? concurrencyStamp)
    {
        if (string.IsNullOrWhiteSpace(concurrencyStamp))
        {
            return;
        }

        if (!string.Equals(revision.ConcurrencyStamp, concurrencyStamp, StringComparison.Ordinal))
        {
            throw new ConflictException(
                "The master card was modified by another user. Refresh and retry."
            );
        }

        revision.ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }

    private async Task SaveWithConcurrencyAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "The master card was modified by another user. Refresh and retry."
            );
        }
    }

    private async Task EnsureCodeAvailableAsync(
        string masterCardCode,
        int? excludeId,
        CancellationToken cancellationToken
    )
    {
        var exists = await context.MasterCards.AnyAsync(
            item =>
                item.MasterCardCode == masterCardCode
                && (excludeId == null || item.Id != excludeId),
            cancellationToken
        );

        if (exists)
        {
            throw new ConflictException($"Master card '{masterCardCode}' already exists.");
        }
    }

    private static IQueryable<MasterCardRow> ApplySort(
        IQueryable<MasterCardRow> query,
        MasterCardListRequest request
    )
    {
        var descending = request.SortDescending;
        var key = request.SortBy?.Trim().ToLowerInvariant();

        var ordered = key switch
        {
            "model" => descending
                ? query.OrderByDescending(row => row.Revision.Model)
                : query.OrderBy(row => row.Revision.Model),
            "partcode" => descending
                ? query.OrderByDescending(row => row.Revision.PartCode)
                : query.OrderBy(row => row.Revision.PartCode),
            "boxtype" => descending
                ? query.OrderByDescending(row =>
                    row.Revision.BoxType == null ? string.Empty : row.Revision.BoxType.Name)
                : query.OrderBy(row =>
                    row.Revision.BoxType == null ? string.Empty : row.Revision.BoxType.Name),
            "version" => descending
                ? query.OrderByDescending(row => row.Revision.Version)
                : query.OrderBy(row => row.Revision.Version),
            "versiondate" => descending
                ? query.OrderByDescending(row => row.Revision.CreatedAtUtc)
                : query.OrderBy(row => row.Revision.CreatedAtUtc),
            "updatedby" => descending
                ? query.OrderByDescending(row => row.Revision.UpdatedBy)
                : query.OrderBy(row => row.Revision.UpdatedBy),
            "noofcolour" => descending
                ? query.OrderByDescending(row => row.Revision.NumberOfPrintingColor)
                : query.OrderBy(row => row.Revision.NumberOfPrintingColor),
            _ => descending
                ? query.OrderByDescending(row => row.Card.MasterCardCode)
                : query.OrderBy(row => row.Card.MasterCardCode),
        };

        // Each row is a distinct master card; the id keeps paging deterministic when the
        // selected sort key ties.
        return ordered.ThenBy(row => row.Card.Id);
    }

    private static string NormalizeCode(string? value)
    {
        var code = RequireText(value, "Master card number", 30).ToUpperInvariant();

        if (!MasterCardCodePattern.IsMatch(code))
        {
            throw new ValidationException(
                "Master card number may only contain letters, digits, hyphens, underscores, and slashes."
            );
        }

        return code;
    }

    private static string NormalizeLookupCode(string? value, string label, int maxLength)
    {
        var code = RequireText(value, label, maxLength).ToUpperInvariant();

        if (!LookupCodePattern.IsMatch(code))
        {
            throw new ValidationException($"{label} may only contain letters, digits, hyphens, underscores, and slashes.");
        }

        return code;
    }

    private static string NormalizePackageCode(string? value)
    {
        var code = RequireText(value, "Package code", 50).ToUpperInvariant();

        if (!PackageCodePattern.IsMatch(code))
        {
            throw new ValidationException(
                "Package code may only contain letters, digits, hyphens, underscores, and slashes."
            );
        }

        return code;
    }

    private static decimal? Dimension(decimal? value, string label)
    {
        if (value is < 0)
        {
            throw new ValidationException($"{label} cannot be negative.");
        }

        return value;
    }

    private static int? OptionalNonNegativeInt(int? value, string label)
    {
        if (value is < 0)
        {
            throw new ValidationException($"{label} cannot be negative.");
        }

        return value;
    }

    private static IReadOnlyList<NormalizedPrice> NormalizePrices(
        IReadOnlyList<MasterCardPriceRequest>? requests
    )
    {
        var result = new List<NormalizedPrice>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var request in requests ?? [])
        {
            var code = NormalizePackageCode(request.PackageCode);
            var quantity = RequireNonNegative(request.Quantity, "Quantity");
            var price = RequireNonNegative(request.PackagePrice, "Package price");
            var remarks = OptionalText(request.Remarks, "Remarks", 500);
            var key = PairKey(code, quantity);

            if (!seen.Add(key))
            {
                throw new ValidationException(
                    $"Duplicate package/quantity pair '{code}' x {Format(quantity)}."
                );
            }

            result.Add(new NormalizedPrice(request.Id, code, quantity, price, remarks));
        }

        return result;
    }

    private static MasterCardPriceHistory BuildHistory(
        MasterCard card,
        MasterCardPrice price,
        PriceChangeType changeType,
        string currency
    ) =>
        new()
        {
            MasterCardId = card.Id,
            PackageCode = price.PackageCode,
            Quantity = price.Quantity,
            PackagePrice = price.PackagePrice,
            Remarks = price.Remarks,
            CurrencyCode = currency,
            ChangeType = changeType,
        };

    private static string PairKey(string packageCode, decimal quantity) =>
        packageCode + "|" + quantity.ToString(CultureInfo.InvariantCulture);

    private static string Format(decimal value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);

    private static string? FormatDimension(decimal? length, decimal? width, decimal? height)
    {
        if (length is null && width is null && height is null)
        {
            return null;
        }

        return $"{FormatOrDash(length)} x {FormatOrDash(width)} x {FormatOrDash(height)}";
    }

    private static string FormatOrDash(decimal? value) =>
        value is null ? "-" : value.Value.ToString("0.##", CultureInfo.InvariantCulture);

    private static string SanitizeFileName(string fileName)
    {
        var cleaned = Path.GetFileName(fileName).Trim();

        if (cleaned.Length > 255)
        {
            cleaned = cleaned[^255..];
        }

        return cleaned;
    }

    private sealed class MasterCardRow
    {
        public MasterCard Card { get; set; } = null!;
        public MasterCardRevision Revision { get; set; } = null!;
    }

    private sealed record NormalizedPrice(
        int? Id,
        string Code,
        decimal Quantity,
        decimal Price,
        string? Remarks
    );
}
