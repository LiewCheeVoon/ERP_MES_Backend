namespace ErpMes.Application.Common.Models;

/// <summary>
/// One page of a larger result set, returned by every paged list endpoint.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
/// <param name="Items">The rows in this page.</param>
/// <param name="Page">The one-based page number.</param>
/// <param name="PageSize">The requested page size.</param>
/// <param name="TotalCount">The total number of matching rows across all pages.</param>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount
)
{
    /// <summary>
    /// The total number of pages.
    /// </summary>
    public int TotalPages => PageSize <= 0 ? 0 : (TotalCount + PageSize - 1) / PageSize;
}
