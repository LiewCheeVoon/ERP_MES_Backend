using ErpMes.Domain.Auth;
using ErpMes.Domain.Common;

namespace ErpMes.Domain.Authorization;

public sealed class RoleEntitlement : BaseAuditableEntity
{
    public int RoleId { get; set; }
    public AppRole Role { get; set; } = null!;

    public int EntitlementId { get; set; }
    public Entitlement Entitlement { get; set; } = null!;
}
