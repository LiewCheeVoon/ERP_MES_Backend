namespace ErpMes.Application.Auth.Models;

/// <summary>
/// A password change request. The current password is required even when the account is flagged
/// to change its password on first login.
/// </summary>
public sealed class ChangePasswordRequest
{
    /// <summary>The current (or initial) password.</summary>
    public string CurrentPassword { get; init; } = string.Empty;

    /// <summary>The new password.</summary>
    public string NewPassword { get; init; } = string.Empty;
}
