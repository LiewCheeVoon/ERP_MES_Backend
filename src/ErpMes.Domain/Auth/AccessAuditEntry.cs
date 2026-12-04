namespace ErpMes.Domain.Auth;

/// <summary>
/// An append-only record of an access-control change (user, role, or entitlement). Entries are
/// never updated or soft-deleted; the current state lives in the audited entities while this
/// table preserves the history of who changed what and why.
/// </summary>
public sealed class AccessAuditEntry
{
    public long Id { get; set; }

    /// <summary>
    /// Machine-readable action, e.g. <c>user.created</c>, <c>role.entitlements.replaced</c>.
    /// </summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>
    /// The authenticated user who performed the action, when known.
    /// </summary>
    public int? ActorUserId { get; set; }

    public string? ActorUserName { get; set; }

    /// <summary>
    /// What changed: <c>User</c>, <c>Role</c>, <c>Application</c>, or <c>Entitlement</c>.
    /// </summary>
    public string TargetType { get; set; } = string.Empty;

    /// <summary>
    /// A stable business key for the target, e.g. a user name, role name, or entitlement code.
    /// </summary>
    public string? TargetKey { get; set; }

    /// <summary>
    /// Optional operator-provided reason for the change.
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// Optional machine-readable diff of the change as JSON. Never contains credentials.
    /// </summary>
    public string? DetailsJson { get; set; }

    public DateTime OccurredAtUtc { get; set; }
}
