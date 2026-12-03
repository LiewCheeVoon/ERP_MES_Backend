using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.MasterCards;
using ErpMes.Application.Erp.MasterCards.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Erp;

[ApiController]
public sealed class MasterCardsController(IMasterCardService service) : ControllerBase
{
    [HttpGet("api/master-cards/lookups")]
    [HasEntitlement(Entitlements.MasterCardsRead)]
    [ProducesResponseType<MasterCardLookupsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MasterCardLookupsDto>> GetLookups(
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetLookupsAsync(cancellationToken));
    }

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

    [HttpPut("api/master-cards/{id:int}/revisions/{version:int}/artwork")]
    [HasEntitlement(Entitlements.MasterCardsWrite)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<MasterCardRevisionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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
