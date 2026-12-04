namespace ErpMes.Application.Authorization.Models;

/// <summary>One access-audit entry.</summary>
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

/// <summary>Query parameters for listing audit entries.</summary>
public sealed class AuditListRequest
{
    /// <summary>Matches the actor name, target key, or action.</summary>
    public string? Search { get; init; }

    /// <summary>Filters to an exact action, e.g. <c>user.created</c>.</summary>
    public string? Action { get; init; }

    /// <summary>Filters to a target type: User, Role, Application, or Entitlement.</summary>
    public string? TargetType { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
