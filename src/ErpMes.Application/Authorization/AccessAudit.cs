using System.Text.Json;
using ErpMes.Application.Common.Interfaces;
using ErpMes.Domain.Auth;

namespace ErpMes.Application.Authorization;

/// <summary>
/// Adds an append-only access-audit entry to the same unit of work as the change it records,
/// so the change and its audit trail commit atomically.
/// </summary>
internal static class AccessAudit
{
    public static void Record(
        IErpMesDbContext context,
        string action,
        string targetType,
        string? targetKey,
        ICurrentUserService actor,
        TimeProvider timeProvider,
        string? reason = null,
        object? details = null
    )
    {
        var entry = new AccessAuditEntry
        {
            Action = action,
            ActorUserId = int.TryParse(actor.UserId, out var id) ? id : null,
            ActorUserName = actor.UserName,
            TargetType = targetType,
            TargetKey = targetKey,
            Reason = reason,
            DetailsJson = details is null ? null : JsonSerializer.Serialize(details),
            OccurredAtUtc = timeProvider.GetUtcNow().UtcDateTime,
        };

        context.AccessAuditEntries.Add(entry);
    }
}
