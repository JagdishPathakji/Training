using System.ComponentModel.DataAnnotations;

namespace CoreDemoProject.Options;

/// <summary>
/// Strongly-typed JWT signing and validation settings.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    [Required]
    public string SecretKey { get; set; } = string.Empty;

    [Range(1, 1440)]
    public int ExpiryMinutes { get; set; } = 30;
}