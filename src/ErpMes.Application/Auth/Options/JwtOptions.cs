namespace ErpMes.Application.Auth.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "ErpMes.API";
    public string Audience { get; set; } = "ErpMes.Client";

    /// <summary>
    /// HMAC signing key. Must be supplied through dotnet user-secrets or environment variables.
    /// </summary>
    public string SigningKey { get; set; } = string.Empty;

    public int ClockSkewSeconds { get; set; } = 30;
}
