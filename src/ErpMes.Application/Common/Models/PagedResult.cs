namespace ErpMes.Application.Common.Models;

/// <summary>
/// One page of a larger result set, returned by every paged list endpoint.
/// </summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount
)
{
    public int TotalPages => PageSize <= 0 ? 0 : (TotalCount + PageSize - 1) / PageSize;
}
