namespace ErpMes.Application.Authorization;

/// <summary>
/// Seeded role names. Users receive entitlements through their roles.
/// </summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Planner = "Planner";
    public const string Operator = "Operator";
    public const string Quality = "Quality";
    public const string Viewer = "Viewer";

    private static readonly HashSet<string> BuiltInNames =
        new(StringComparer.OrdinalIgnoreCase) { Admin, Planner, Operator, Quality, Viewer };

    /// <summary>
    /// Built-in roles are seeded and cannot be renamed or deleted through the admin API.
    /// </summary>
    public static bool IsBuiltIn(string name) => BuiltInNames.Contains(name);
}
