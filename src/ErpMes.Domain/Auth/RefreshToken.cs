using ErpMes.Domain.Common;

namespace ErpMes.Domain.Auth;

public sealed class RefreshToken : BaseAuditableEntity
{
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public int? SessionId { get; set; }
    public AppUserSession? Session { get; set; }

    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }
    public string? RevokedByIp { get; set; }
    public string? RevocationReason { get; set; }

    public string? ReplacedByTokenHash { get; set; }
    public string? CreatedByIp { get; set; }
}
