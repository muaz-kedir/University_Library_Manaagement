namespace Library.Api.Extensions;

/// <summary>
/// Configuration options for React frontend CORS access (section "Cors").
/// </summary>
public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public const string PolicyName = "UlmsFrontend";

    public string[] AllowedOrigins { get; set; } = [];
}
