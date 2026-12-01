using ErpMes.Domain.Common;

namespace ErpMes.Domain.Auth;

public sealed class AppUserRole : BaseAuditableEntity
{
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public int RoleId { get; set; }
    public AppRole Role { get; set; } = null!;
}
