namespace ErpMes.Application.Authorization.Models;

public sealed record AuditEntryDto(
    long Id,
    string Action,
    string? ActorUserName,
    string TargetType,
    string? TargetKey,
    string? Reason,
    string? DetailsJson,
    DateTime OccurredAtUtc
);

public sealed class AuditListRequest
{
    public string? Search { get; init; }
    public string? Action { get; init; }
    public string? TargetType { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
