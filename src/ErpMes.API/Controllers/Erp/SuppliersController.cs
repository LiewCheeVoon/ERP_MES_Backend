using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.Suppliers;
using ErpMes.Application.Erp.Suppliers.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Erp;

/// <summary>
/// Supplier management: purchasing profile, payment terms, contacts, certifications, and bank
/// accounts. Read requires <c>erp.suppliers.read</c>; write requires <c>erp.suppliers.write</c>.
/// </summary>
[ApiController]
[Route("api/suppliers")]
public sealed class SuppliersController(ISupplierService service) : ControllerBase
{
    /// <summary>
    /// Lists suppliers with paging, a text search, and an optional status filter.
    /// </summary>
    /// <param name="request">Search, status, page, and page size.</param>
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

    /// <summary>
    /// Returns a supplier with its contacts, certifications, and bank accounts.
    /// </summary>
    /// <param name="id">The supplier id.</param>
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

    /// <summary>
    /// Creates a supplier with its contacts, certifications, and bank accounts. The code is
    /// trimmed, upper-cased, and unique among non-deleted suppliers.
    /// </summary>
    /// <param name="request">The supplier and its child records.</param>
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

    /// <summary>
    /// Updates a supplier with its contacts, certifications, and bank accounts. Rows with an id
    /// are updated, rows without one are added, and omitted rows are soft-deleted.
    /// </summary>
    /// <param name="id">The supplier id.</param>
    /// <param name="request">The supplier and its child records.</param>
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

    /// <summary>
    /// Sets the supplier status to suspended.
    /// </summary>
    /// <param name="id">The supplier id.</param>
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

    /// <summary>
    /// Sets the supplier status to active.
    /// </summary>
    /// <param name="id">The supplier id.</param>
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

    /// <summary>
    /// Soft-deletes a supplier; the code can then be reused.
    /// </summary>
    /// <param name="id">The supplier id.</param>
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
