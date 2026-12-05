using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.MasterCards;
using ErpMes.Application.Erp.MasterCards.Models;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ErpMes.API.Controllers.Erp;

[ApiController]
[SwaggerTag(
    "Master cards: customer-owned product specifications with versioned revisions, process "
        + "routing, artwork, and pricing. Technical read uses erp.mastercards.read; write uses "
        + "erp.mastercards.write; pricing uses erp.mastercards.pricing.read / "
        + "erp.mastercards.pricing.write."
)]
public sealed class MasterCardsController(IMasterCardService service) : ControllerBase
{
    [HttpGet("api/master-cards/lookups")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [SwaggerOperation(
        Summary = "Get lookups",
        Description = "Returns the box type and unit-of-measure lookups used by the master card "
            + "editor."
    )]
    [ProducesResponseType<MasterCardLookupsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MasterCardLookupsDto>> GetLookups(
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetLookupsAsync(cancellationToken));
    }

    [HttpPost("api/master-cards/lookups/box-types")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [SwaggerOperation(
        Summary = "Add box type",
        Description = "Adds a box type lookup value."
    )]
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

    [HttpPost("api/master-cards/lookups/uoms")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [SwaggerOperation(
        Summary = "Add unit of measure",
        Description = "Adds a unit-of-measure lookup value."
    )]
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

    [HttpGet("api/master-cards/lookups/box-types/{id:int}")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [SwaggerOperation(
        Summary = "Get box type",
        Description = "Returns one box type lookup value."
    )]
    [ProducesResponseType<BoxTypeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BoxTypeDto>> GetBoxType(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetBoxTypeAsync(id, cancellationToken));
    }

    [HttpGet("api/master-cards/lookups/uoms/{id:int}")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [SwaggerOperation(
        Summary = "Get unit of measure",
        Description = "Returns one unit-of-measure lookup value."
    )]
    [ProducesResponseType<UomDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UomDto>> GetUom(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetUomAsync(id, cancellationToken));
    }

    [HttpGet("api/customers/{customerId:int}/master-cards")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [SwaggerOperation(
        Summary = "List master cards",
        Description = "Lists a customer's master cards with paging, search, and status/sort "
            + "options."
    )]
    [ProducesResponseType<PagedResult<MasterCardListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<MasterCardListItemDto>>> GetMasterCards(
        int customerId,
        [FromQuery] MasterCardListRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetMasterCardsAsync(customerId, request, cancellationToken));
    }

    [HttpPost("api/customers/{customerId:int}/master-cards")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [SwaggerOperation(
        Summary = "Create master card",
        Description = "Creates a master card with its first revision. The master card number is "
            + "immutable after creation and globally unique."
    )]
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

    [HttpGet("api/master-cards/{id:int}")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [SwaggerOperation(
        Summary = "Get master card",
        Description = "Returns a master card with its latest revision and revision summaries."
    )]
    [ProducesResponseType<MasterCardDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MasterCardDto>> GetMasterCard(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetMasterCardAsync(id, cancellationToken));
    }

    [HttpPut("api/master-cards/{id:int}")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [SwaggerOperation(
        Summary = "Update master card",
        Description = "Updates the latest revision's specification and routing, plus the card "
            + "status. Send the latest revision's concurrencyStamp for optimistic concurrency."
    )]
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

    [HttpPost("api/master-cards/{id:int}/revisions")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [SwaggerOperation(
        Summary = "Create revision",
        Description = "Creates a new revision by copying the latest one. Only the latest revision "
            + "can be edited."
    )]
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

    [HttpDelete("api/master-cards/{id:int}")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [SwaggerOperation(
        Summary = "Delete master card",
        Description = "Soft-deletes a master card."
    )]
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

    [HttpGet("api/master-cards/{id:int}/revisions/{version:int}")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [SwaggerOperation(
        Summary = "Get revision",
        Description = "Returns a specific revision's specification and routing."
    )]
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

    [HttpGet("api/master-cards/{id:int}/revisions/{version:int}/artwork")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [SwaggerOperation(
        Summary = "Download artwork",
        Description = "Downloads a revision's artwork image."
    )]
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

    [HttpPut("api/master-cards/{id:int}/revisions/{version:int}/artwork")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [Consumes("multipart/form-data")]
    [SwaggerOperation(
        Summary = "Upload artwork",
        Description = "Uploads artwork to the latest revision (JPEG/PNG/WebP/GIF, up to 5 MB). "
            + "Uploading to an older revision is rejected with a conflict."
    )]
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

    [HttpGet("api/master-cards/{id:int}/export")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [SwaggerOperation(
        Summary = "Export technical PDF",
        Description = "Downloads a PDF of the revision's specification, process flow, and artwork. "
            + "Pricing is excluded from the technical export."
    )]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Export(
        int id,
        [FromQuery, SwaggerParameter("The revision version number.")] int version,
        CancellationToken cancellationToken
    )
    {
        var export = await service.ExportAsync(id, version, cancellationToken);

        return File(export.Content, export.ContentType, export.FileName);
    }

    [HttpGet("api/master-cards/{id:int}/pricing")]
    [HasEntitlement(Entitlements.MasterCardsPricingRead)]
    [SwaggerOperation(
        Summary = "Get prices",
        Description = "Returns the master card's current prices (one per package code and "
            + "quantity)."
    )]
    [ProducesResponseType<IReadOnlyList<MasterCardPriceDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MasterCardPriceDto>>> GetPrices(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetPricesAsync(id, cancellationToken));
    }

    [HttpPut("api/master-cards/{id:int}/pricing")]
    [HasEntitlement(Entitlements.MasterCardsPricingWrite)]
    [SwaggerOperation(
        Summary = "Update prices",
        Description = "Replaces the master card's current prices, recording prior values in "
            + "history."
    )]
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

    [HttpGet("api/master-cards/{id:int}/pricing/history")]
    [HasEntitlement(Entitlements.MasterCardsPricingRead)]
    [SwaggerOperation(
        Summary = "Get price history",
        Description = "Returns the master card's append-only price history."
    )]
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
