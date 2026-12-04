namespace ErpMes.Application.Auth.Models;

/// <summary>
/// Login credentials.
/// </summary>
public sealed class LoginRequest
{
    /// <summary>The user name.</summary>
    public string UserName { get; init; } = string.Empty;

    /// <summary>The password.</summary>
    public string Password { get; init; } = string.Empty;
}
