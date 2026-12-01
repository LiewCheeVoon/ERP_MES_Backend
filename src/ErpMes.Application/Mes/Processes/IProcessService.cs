using ErpMes.Application.Common.Models;
using ErpMes.Application.Mes.Processes.Models;

namespace ErpMes.Application.Mes.Processes;

public interface IProcessService
{
    Task<PagedResult<ProcessListItemDto>> GetProcessesAsync(
        ProcessListRequest request,
        CancellationToken cancellationToken = default
    );

    Task<ProcessDto> GetProcessAsync(int id, CancellationToken cancellationToken = default);

    Task<ProcessDto> CreateProcessAsync(
        CreateProcessRequest request,
        CancellationToken cancellationToken = default
    );

    Task<ProcessDto> UpdateProcessAsync(
        int id,
        UpdateProcessRequest request,
        CancellationToken cancellationToken = default
    );

    Task DeleteProcessAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OperatorDto>> GetOperatorsAsync(
        CancellationToken cancellationToken = default
    );
}
