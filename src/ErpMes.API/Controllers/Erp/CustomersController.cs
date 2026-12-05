using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.Customers;
using ErpMes.Application.Erp.Customers.Models;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ErpMes.API.Controllers.Erp;

[ApiController]
[Route("api/customers")]
[SwaggerTag(
    "Customer management: billing profile, sales terms, contacts, and branches. Read requires "
        + "erp.customers.read; write requires erp.customers.write."
)]
public sealed class CustomersController(ICustomerService service) : ControllerBase
{
    [HttpGet]
    [HasEntitlement(Entitlements.CustomersRead)]
    [SwaggerOperation(
        Summary = "List customers",
        Description = "Lists customers with paging, a text search, and an optional status filter."
    )]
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
    [SwaggerOperation(
        Summary = "Get customer",
        Description = "Returns a customer with its contacts and branches."
    )]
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
    [SwaggerOperation(
        Summary = "Create customer",
        Description = "Creates a customer with its contacts and branches. The code is trimmed, "
            + "upper-cased, and unique among non-deleted customers."
    )]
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
    [SwaggerOperation(
        Summary = "Update customer",
        Description = "Updates a customer with its contacts and branches. Rows with an id are "
            + "updated, rows without one are added, and omitted rows are soft-deleted."
    )]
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
    [SwaggerOperation(
        Summary = "Suspend customer",
        Description = "Sets the customer status to suspended."
    )]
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
    [SwaggerOperation(
        Summary = "Activate customer",
        Description = "Sets the customer status to active."
    )]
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
    [SwaggerOperation(
        Summary = "Delete customer",
        Description = "Soft-deletes a customer; the code can then be reused."
    )]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCustomer(int id, CancellationToken cancellationToken)
    {
        await service.DeleteCustomerAsync(id, cancellationToken);

        return NoContent();
    }
}
