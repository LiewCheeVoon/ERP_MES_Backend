using ErpMes.Domain.Common;

namespace ErpMes.Domain.Auth;

public sealed class AppUser : BaseAuditableEntity
{
    public string UserName { get; set; } = string.Empty;
    public string NormalizedUserName { get; set; } = string.Empty;

    public string? Email { get; set; }
    public string? NormalizedEmail { get; set; }

    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string SecurityStamp { get; set; } = string.Empty;

    /// <summary>
    /// Optional short alias (e.g. initials) shown alongside the display name.
    /// </summary>
    public string? ShortName { get; set; }

    /// <summary>
    /// Optional contact number.
    /// </summary>
    public string? ContactNumber { get; set; }

    /// <summary>
    /// When set, the user must choose a new password (via change-password) before normal use.
    /// Set when an administrator creates an account with an initial password.
    /// </summary>
    public bool MustChangePassword { get; set; }

    /// <summary>
    /// Compared on user edits so a stale save is rejected with a conflict instead of silently
    /// overwriting a newer change.
    /// </summary>
    public string ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString("N");

    public bool IsActive { get; set; } = true;
    public int AccessFailedCount { get; set; }
    public DateTime? LockoutEndUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }

    public ICollection<AppUserRole> UserRoles { get; set; } = new List<AppUserRole>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<AppUserSession> Sessions { get; set; } = new List<AppUserSession>();
}
