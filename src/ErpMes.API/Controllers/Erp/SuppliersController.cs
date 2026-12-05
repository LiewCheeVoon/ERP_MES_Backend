using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.Suppliers;
using ErpMes.Application.Erp.Suppliers.Models;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ErpMes.API.Controllers.Erp;

[ApiController]
[Route("api/suppliers")]
[SwaggerTag(
    "Supplier management: purchasing profile, payment terms, contacts, certifications, and bank "
        + "accounts. Read requires erp.suppliers.read; write requires erp.suppliers.write."
)]
public sealed class SuppliersController(ISupplierService service) : ControllerBase
{
    [HttpGet]
    [HasEntitlement(Entitlements.SuppliersRead)]
    [SwaggerOperation(
        Summary = "List suppliers",
        Description = "Lists suppliers with paging, a text search, and an optional status filter."
    )]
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
    [SwaggerOperation(
        Summary = "Get supplier",
        Description = "Returns a supplier with its contacts, certifications, and bank accounts."
    )]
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
    [SwaggerOperation(
        Summary = "Create supplier",
        Description = "Creates a supplier with its contacts, certifications, and bank accounts. "
            + "The code is trimmed, upper-cased, and unique among non-deleted suppliers."
    )]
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
    [SwaggerOperation(
        Summary = "Update supplier",
        Description = "Updates a supplier with its contacts, certifications, and bank accounts. "
            + "Rows with an id are updated, rows without one are added, and omitted rows are "
            + "soft-deleted."
    )]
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
    [SwaggerOperation(
        Summary = "Suspend supplier",
        Description = "Sets the supplier status to suspended."
    )]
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
    [SwaggerOperation(
        Summary = "Activate supplier",
        Description = "Sets the supplier status to active."
    )]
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
    [SwaggerOperation(
        Summary = "Delete supplier",
        Description = "Soft-deletes a supplier; the code can then be reused."
    )]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSupplier(int id, CancellationToken cancellationToken)
    {
        await service.DeleteSupplierAsync(id, cancellationToken);

        return NoContent();
    }
}
