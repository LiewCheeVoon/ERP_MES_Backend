using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.Suppliers;
using ErpMes.Application.Erp.Suppliers.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Erp;

[ApiController]
[Route("api/suppliers")]
public sealed class SuppliersController(ISupplierService service) : ControllerBase
{
    [HttpGet]
    [HasEntitlement(Entitlements.SuppliersRead)]
    [ProducesResponseType<PagedResult<SupplierListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<SupplierListItemDto>>> GetSuppliers(
        [FromQuery] SupplierListRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetSuppliersAsync(request, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [HasEntitlement(Entitlements.SuppliersRead)]
    [ProducesResponseType<SupplierDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SupplierDto>> GetSupplier(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetSupplierAsync(id, cancellationToken));
    }

    [HttpPost]
    [HasEntitlement(Entitlements.SuppliersWrite)]
    [ProducesResponseType<SupplierDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SupplierDto>> CreateSupplier(
        CreateSupplierRequest request,
        CancellationToken cancellationToken
    )
    {
        var supplier = await service.CreateSupplierAsync(request, cancellationToken);

        return Created($"/api/suppliers/{supplier.Id}", supplier);
    }

    [HttpPut("{id:int}")]
    [HasEntitlement(Entitlements.SuppliersWrite)]
    [ProducesResponseType<SupplierDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SupplierDto>> UpdateSupplier(
        int id,
        UpdateSupplierRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.UpdateSupplierAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:int}/suspend")]
    [HasEntitlement(Entitlements.SuppliersWrite)]
    [ProducesResponseType<SupplierDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SupplierDto>> SuspendSupplier(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.SuspendSupplierAsync(id, cancellationToken));
    }

    [HttpPost("{id:int}/activate")]
    [HasEntitlement(Entitlements.SuppliersWrite)]
    [ProducesResponseType<SupplierDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SupplierDto>> ActivateSupplier(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.ActivateSupplierAsync(id, cancellationToken));
    }

    [HttpDelete("{id:int}")]
    [HasEntitlement(Entitlements.SuppliersWrite)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSupplier(int id, CancellationToken cancellationToken)
    {
        await service.DeleteSupplierAsync(id, cancellationToken);

        return NoContent();
    }
}
