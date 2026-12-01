using ErpMes.Domain.Authorization;
using ErpMes.Domain.Common;

namespace ErpMes.Domain.Auth;

public sealed class AppRole : BaseAuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<AppUserRole> UserRoles { get; set; } = new List<AppUserRole>();
    public ICollection<RoleEntitlement> RoleEntitlements { get; set; } =
        new List<RoleEntitlement>();
}
