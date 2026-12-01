using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.Customers;
using ErpMes.Application.Erp.Customers.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Erp;

[ApiController]
[Route("api/customers")]
public sealed class CustomersController(ICustomerService service) : ControllerBase
{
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
