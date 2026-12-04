using ErpMes.Domain.Common;

namespace ErpMes.Domain.Auth;

public sealed class AppUserRole : BaseAuditableEntity
{
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public int RoleId { get; set; }
    public AppRole Role { get; set; } = null!;

    /// <summary>
    /// True when this assignment was created by the Development seeder. The seeder adds new
    /// seeded assignments and respects their removal, but never touches assignments an
    /// administrator created manually.
    /// </summary>
    public bool IsSeeded { get; set; }
}
