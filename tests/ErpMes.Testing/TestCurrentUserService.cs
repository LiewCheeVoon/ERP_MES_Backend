using ErpMes.Application.Common.Interfaces;

namespace ErpMes.Testing;

/// <summary>
/// Deterministic current-user values for the audit interceptor in tests.
/// </summary>
public sealed class TestCurrentUserService : ICurrentUserService
{
    public string? UserId { get; set; } = "test-user";
    public string? UserName { get; set; } = "Test User";
}
