using ErpMes.Domain.Common;

namespace ErpMes.Domain.Authorization;

/// <summary>
/// A granular permission such as erp.products.read. Codes are immutable once created.
/// </summary>
public sealed class Entitlement : BaseAuditableEntity
{
    public int ApplicationModuleId { get; set; }
    public ApplicationModule ApplicationModule { get; set; } = null!;

    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<RoleEntitlement> RoleEntitlements { get; set; } =
        new List<RoleEntitlement>();
}
