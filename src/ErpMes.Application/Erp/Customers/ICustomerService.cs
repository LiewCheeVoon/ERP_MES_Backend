using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.Customers.Models;

namespace ErpMes.Application.Erp.Customers;

public interface ICustomerService
{
    Task<PagedResult<CustomerListItemDto>> GetCustomersAsync(
        CustomerListRequest request,
        CancellationToken cancellationToken = default
    );

    Task<CustomerDto> GetCustomerAsync(int id, CancellationToken cancellationToken = default);

    Task<CustomerDto> CreateCustomerAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default
    );

    Task<CustomerDto> UpdateCustomerAsync(
        int id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default
    );

    Task<CustomerDto> SuspendCustomerAsync(
        int id,
        CancellationToken cancellationToken = default
    );

    Task<CustomerDto> ActivateCustomerAsync(
        int id,
        CancellationToken cancellationToken = default
    );

    Task DeleteCustomerAsync(int id, CancellationToken cancellationToken = default);
}
