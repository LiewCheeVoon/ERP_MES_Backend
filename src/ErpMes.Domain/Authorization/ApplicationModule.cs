using ErpMes.Domain.Common;

namespace ErpMes.Domain.Authorization;

/// <summary>
/// Groups entitlements under an application or module boundary (for example erp or mes).
/// </summary>
public sealed class ApplicationModule : BaseAuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Entitlement> Entitlements { get; set; } = new List<Entitlement>();
}
