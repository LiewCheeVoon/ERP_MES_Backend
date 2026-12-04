using ErpMes.Domain.Auth;
using ErpMes.Domain.Common;

namespace ErpMes.Domain.Authorization;

public sealed class RoleEntitlement : BaseAuditableEntity
{
    public int RoleId { get; set; }
    public AppRole Role { get; set; } = null!;

    public int EntitlementId { get; set; }
    public Entitlement Entitlement { get; set; } = null!;

    /// <summary>
    /// True when this grant was created by the Development seeder. The seeder adds new seeded
    /// grants and respects the removal of seeded grants, but never touches grants an
    /// administrator created manually.
    /// </summary>
    public bool IsSeeded { get; set; }
}
