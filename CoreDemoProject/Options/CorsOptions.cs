using System.ComponentModel.DataAnnotations;

namespace CoreDemoProject.Options;

/// <summary>
/// Strongly-typed CORS origins bound from the "Cors" section in appsettings.json.
/// </summary>
public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    [Required]
    [MinLength(1, ErrorMessage = "At least one Cors:AllowedOrigins entry is required.")]
    public string[] AllowedOrigins { get; set; } = Array.Empty<string>();
}