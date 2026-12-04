using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.MasterCards;
using ErpMes.Application.Erp.MasterCards.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Erp;

/// <summary>
/// Master cards: customer-owned product specifications with versioned revisions, process
/// routing, artwork, and pricing. Technical read uses <c>erp.mastercards.read</c>; write uses
/// <c>erp.mastercards.write</c>; pricing uses <c>erp.mastercards.pricing.read</c> /
/// <c>erp.mastercards.pricing.write</c>.
/// </summary>
[ApiController]
public sealed class MasterCardsController(IMasterCardService service) : ControllerBase
{
    /// <summary>
    /// Returns the box type and unit-of-measure lookups used by the master card editor.
    /// </summary>
    [HttpGet("api/master-cards/lookups")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [ProducesResponseType<MasterCardLookupsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MasterCardLookupsDto>> GetLookups(
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetLookupsAsync(cancellationToken));
    }

    /// <summary>
    /// Adds a box type lookup value.
    /// </summary>
    /// <param name="request">The box type code and name.</param>
    [HttpPost("api/master-cards/lookups/box-types")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [ProducesResponseType<BoxTypeDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BoxTypeDto>> AddBoxType(
        AddBoxTypeRequest request,
        CancellationToken cancellationToken
    )
    {
        var boxType = await service.AddBoxTypeAsync(request, cancellationToken);

        return Created($"/api/master-cards/lookups/box-types/{boxType.Id}", boxType);
    }

    /// <summary>
    /// Adds a unit-of-measure lookup value.
    /// </summary>
    /// <param name="request">The unit-of-measure code.</param>
    [HttpPost("api/master-cards/lookups/uoms")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [ProducesResponseType<UomDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UomDto>> AddUom(
        AddUomRequest request,
        CancellationToken cancellationToken
    )
    {
        var uom = await service.AddUomAsync(request, cancellationToken);

        return Created($"/api/master-cards/lookups/uoms/{uom.Id}", uom);
    }

    /// <summary>
    /// Lists a customer's master cards with paging, search, and status/sort options.
    /// </summary>
    /// <param name="customerId">The customer id.</param>
    /// <param name="request">Search, active filter, sort, page, and page size.</param>
    [HttpGet("api/customers/{customerId:int}/master-cards")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [ProducesResponseType<PagedResult<MasterCardListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<MasterCardListItemDto>>> GetMasterCards(
        int customerId,
        [FromQuery] MasterCardListRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetMasterCardsAsync(customerId, request, cancellationToken));
    }

    /// <summary>
    /// Creates a master card with its first revision. The master card number is immutable after
    /// creation and globally unique.
    /// </summary>
    /// <param name="customerId">The customer id.</param>
    /// <param name="request">The master card number and initial specification.</param>
    [HttpPost("api/customers/{customerId:int}/master-cards")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [ProducesResponseType<MasterCardDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MasterCardDto>> CreateMasterCard(
        int customerId,
        CreateMasterCardRequest request,
        CancellationToken cancellationToken
    )
    {
        var card = await service.CreateMasterCardAsync(customerId, request, cancellationToken);

        return Created($"/api/master-cards/{card.Id}", card);
    }

    /// <summary>
    /// Returns a master card with its latest revision and revision summaries.
    /// </summary>
    /// <param name="id">The master card id.</param>
    [HttpGet("api/master-cards/{id:int}")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [ProducesResponseType<MasterCardDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MasterCardDto>> GetMasterCard(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetMasterCardAsync(id, cancellationToken));
    }

    /// <summary>
    /// Updates the latest revision's specification and routing, plus the card status. Send the
    /// latest revision's <c>concurrencyStamp</c> for optimistic concurrency.
    /// </summary>
    /// <param name="id">The master card id.</param>
    /// <param name="request">The specification, routing, status, and concurrency stamp.</param>
    [HttpPut("api/master-cards/{id:int}")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [ProducesResponseType<MasterCardDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MasterCardDto>> UpdateMasterCard(
        int id,
        UpdateMasterCardRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.UpdateMasterCardAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Creates a new revision by copying the latest one. Only the latest revision can be edited.
    /// </summary>
    /// <param name="id">The master card id.</param>
    [HttpPost("api/master-cards/{id:int}/revisions")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [ProducesResponseType<MasterCardRevisionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MasterCardRevisionDto>> CreateRevision(
        int id,
        CancellationToken cancellationToken
    )
    {
        var revision = await service.CreateRevisionAsync(id, cancellationToken);

        return Created(
            $"/api/master-cards/{id}/revisions/{revision.Version}",
            revision
        );
    }

    /// <summary>
    /// Soft-deletes a master card.
    /// </summary>
    /// <param name="id">The master card id.</param>
    [HttpDelete("api/master-cards/{id:int}")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteMasterCard(
        int id,
        CancellationToken cancellationToken
    )
    {
        await service.DeleteMasterCardAsync(id, cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Returns a specific revision's specification and routing.
    /// </summary>
    /// <param name="id">The master card id.</param>
    /// <param name="version">The revision version number.</param>
    [HttpGet("api/master-cards/{id:int}/revisions/{version:int}")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [ProducesResponseType<MasterCardRevisionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MasterCardRevisionDto>> GetRevision(
        int id,
        int version,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetRevisionAsync(id, version, cancellationToken));
    }

    /// <summary>
    /// Downloads a revision's artwork image.
    /// </summary>
    /// <param name="id">The master card id.</param>
    /// <param name="version">The revision version number.</param>
    [HttpGet("api/master-cards/{id:int}/revisions/{version:int}/artwork")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetArtwork(
        int id,
        int version,
        CancellationToken cancellationToken
    )
    {
        var artwork = await service.GetArtworkAsync(id, version, cancellationToken);

        return File(artwork.Content, artwork.ContentType, artwork.FileName);
    }

    /// <summary>
    /// Uploads artwork to the latest revision (JPEG/PNG/WebP/GIF, up to 5 MB). Uploading to an
    /// older revision is rejected with a conflict.
    /// </summary>
    /// <param name="id">The master card id.</param>
    /// <param name="version">The revision version number.</param>
    /// <param name="file">The artwork image file.</param>
    [HttpPut("api/master-cards/{id:int}/revisions/{version:int}/artwork")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<MasterCardRevisionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MasterCardRevisionDto>> SetArtwork(
        int id,
        int version,
        IFormFile? file,
        CancellationToken cancellationToken
    )
    {
        if (file is null)
        {
            return BadRequest();
        }

        await using var stream = file.OpenReadStream();

        var revision = await service.SetArtworkAsync(
            id,
            version,
            file.FileName,
            file.ContentType,
            stream,
            cancellationToken
        );

        return Ok(revision);
    }

    /// <summary>
    /// Downloads a PDF of the revision's specification, process flow, and artwork. Pricing is
    /// excluded from the technical export.
    /// </summary>
    /// <param name="id">The master card id.</param>
    /// <param name="version">The revision version number.</param>
    [HttpGet("api/master-cards/{id:int}/export")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Export(
        int id,
        [FromQuery] int version,
        CancellationToken cancellationToken
    )
    {
        var export = await service.ExportAsync(id, version, cancellationToken);

        return File(export.Content, export.ContentType, export.FileName);
    }

    /// <summary>
    /// Returns the master card's current prices (one per package code and quantity).
    /// </summary>
    /// <param name="id">The master card id.</param>
    [HttpGet("api/master-cards/{id:int}/pricing")]
    [HasEntitlement(Entitlements.MasterCardsPricingRead)]
    [ProducesResponseType<IReadOnlyList<MasterCardPriceDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MasterCardPriceDto>>> GetPrices(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetPricesAsync(id, cancellationToken));
    }

    /// <summary>
    /// Replaces the master card's current prices, recording prior values in history.
    /// </summary>
    /// <param name="id">The master card id.</param>
    /// <param name="request">The prices to set.</param>
    [HttpPut("api/master-cards/{id:int}/pricing")]
    [HasEntitlement(Entitlements.MasterCardsPricingWrite)]
    [ProducesResponseType<IReadOnlyList<MasterCardPriceDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<MasterCardPriceDto>>> UpdatePrices(
        int id,
        UpdatePricesRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.UpdatePricesAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Returns the master card's append-only price history.
    /// </summary>
    /// <param name="id">The master card id.</param>
    [HttpGet("api/master-cards/{id:int}/pricing/history")]
    [HasEntitlement(Entitlements.MasterCardsPricingRead)]
    [ProducesResponseType<IReadOnlyList<MasterCardPriceHistoryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MasterCardPriceHistoryDto>>> GetPriceHistory(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetPriceHistoryAsync(id, cancellationToken));
    }
}
