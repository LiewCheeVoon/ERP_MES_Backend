using ErpMes.Application.Common.Models;
using ErpMes.Application.Erp.Suppliers.Models;

namespace ErpMes.Application.Erp.Suppliers;

public interface ISupplierService
{
    Task<PagedResult<SupplierListItemDto>> GetSuppliersAsync(
        SupplierListRequest request,
        CancellationToken cancellationToken = default
    );

    Task<SupplierDto> GetSupplierAsync(int id, CancellationToken cancellationToken = default);

    Task<SupplierDto> CreateSupplierAsync(
        CreateSupplierRequest request,
        CancellationToken cancellationToken = default
    );

    Task<SupplierDto> UpdateSupplierAsync(
        int id,
        UpdateSupplierRequest request,
        CancellationToken cancellationToken = default
    );

    Task<SupplierDto> SuspendSupplierAsync(
        int id,
        CancellationToken cancellationToken = default
    );

    Task<SupplierDto> ActivateSupplierAsync(
        int id,
        CancellationToken cancellationToken = default
    );

    Task DeleteSupplierAsync(int id, CancellationToken cancellationToken = default);
}
