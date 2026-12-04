using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.Customers;
using ErpMes.Application.Erp.Customers.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Erp;

/// <summary>
/// Customer management: billing profile, sales terms, contacts, and branches. Read requires
/// <c>erp.customers.read</c>; write requires <c>erp.customers.write</c>.
/// </summary>
[ApiController]
[Route("api/customers")]
public sealed class CustomersController(ICustomerService service) : ControllerBase
{
    /// <summary>
    /// Lists customers with paging, a text search, and an optional status filter.
    /// </summary>
    /// <param name="request">Search, status, page, and page size.</param>
    [HttpGet]
    [HasEntitlement(Entitlements.CustomersRead)]
    [ProducesResponseType<PagedResult<CustomerListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<CustomerListItemDto>>> GetCustomers(
        [FromQuery] CustomerListRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetCustomersAsync(request, cancellationToken));
    }

    /// <summary>
    /// Returns a customer with its contacts and branches.
    /// </summary>
    /// <param name="id">The customer id.</param>
    [HttpGet("{id:int}")]
    [HasEntitlement(Entitlements.CustomersRead)]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDto>> GetCustomer(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetCustomerAsync(id, cancellationToken));
    }

    /// <summary>
    /// Creates a customer with its contacts and branches. The code is trimmed, upper-cased, and
    /// unique among non-deleted customers.
    /// </summary>
    /// <param name="request">The customer and its contacts and branches.</param>
    [HttpPost]
    [HasEntitlement(Entitlements.CustomersWrite)]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerDto>> CreateCustomer(
        CreateCustomerRequest request,
        CancellationToken cancellationToken
    )
    {
        var customer = await service.CreateCustomerAsync(request, cancellationToken);

        return Created($"/api/customers/{customer.Id}", customer);
    }

    /// <summary>
    /// Updates a customer with its contacts and branches. Rows with an id are updated, rows
    /// without one are added, and omitted rows are soft-deleted.
    /// </summary>
    /// <param name="id">The customer id.</param>
    /// <param name="request">The customer and its contacts and branches.</param>
    [HttpPut("{id:int}")]
    [HasEntitlement(Entitlements.CustomersWrite)]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerDto>> UpdateCustomer(
        int id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.UpdateCustomerAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Sets the customer status to suspended.
    /// </summary>
    /// <param name="id">The customer id.</param>
    [HttpPost("{id:int}/suspend")]
    [HasEntitlement(Entitlements.CustomersWrite)]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDto>> SuspendCustomer(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.SuspendCustomerAsync(id, cancellationToken));
    }

    /// <summary>
    /// Sets the customer status to active.
    /// </summary>
    /// <param name="id">The customer id.</param>
    [HttpPost("{id:int}/activate")]
    [HasEntitlement(Entitlements.CustomersWrite)]
    [ProducesResponseType<CustomerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDto>> ActivateCustomer(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.ActivateCustomerAsync(id, cancellationToken));
    }

    /// <summary>
    /// Soft-deletes a customer; the code can then be reused.
    /// </summary>
    /// <param name="id">The customer id.</param>
    [HttpDelete("{id:int}")]
    [HasEntitlement(Entitlements.CustomersWrite)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCustomer(int id, CancellationToken cancellationToken)
    {
        await service.DeleteCustomerAsync(id, cancellationToken);

        return NoContent();
    }
}
