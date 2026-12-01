using ErpMes.Domain.Common;

namespace ErpMes.Domain.Auth;

/// <summary>
/// A login session. The session has an absolute expiry and survives refresh-token rotation.
/// </summary>
public sealed class AppUserSession : BaseAuditableEntity
{
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? LastSeenAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }
    public string? RevokedByIp { get; set; }
    public string? RevocationReason { get; set; }

    public string? CreatedByIp { get; set; }

    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
