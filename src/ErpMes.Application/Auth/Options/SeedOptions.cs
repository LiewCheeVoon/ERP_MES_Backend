namespace ErpMes.Application.Auth.Options;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public string AdminUserName { get; set; } = "admin";
    public string AdminEmail { get; set; } = "admin@erpmes.local";
    public string AdminDisplayName { get; set; } = "System Administrator";

    /// <summary>
    /// Development-only admin password. Supply through dotnet user-secrets.
    /// When empty, the seeder skips creating the admin user.
    /// </summary>
    public string AdminPassword { get; set; } = string.Empty;
}
