using System.ComponentModel.DataAnnotations;

namespace CoreDemoProject.Models.DTO;

/// <summary>
/// Represents the request payload used to authenticate and obtain a JWT access token.
/// </summary>
public sealed class dtoLoginRequest
{
    /// <summary>
    /// Gets or sets the registered username or email address.
    /// </summary>
    [Required(ErrorMessage = "Identifier is required.")]
    [StringLength(255)]
    public string Identifier { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the plain-text account password.
    /// </summary>
    [Required(ErrorMessage = "Password is required.")]
    [StringLength(128, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Represents the authentication response containing the signed JWT bearer token.
/// </summary>
public sealed class dtoLoginResponse
{
    /// <summary>
    /// Gets or sets the authentication status message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the signed JWT access token.
    /// </summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the token type (always Bearer).
    /// </summary>
    public string TokenType { get; set; } = "Bearer";

    /// <summary>
    /// Gets or sets the token lifetime in seconds.
    /// </summary>
    public int ExpiresIn { get; set; }

    /// <summary>
    /// Gets or sets the unique identifier of the authenticated user.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the authenticated username.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the authenticated email address.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the list of role names assigned to the authenticated user.
    /// </summary>
    public List<string> Roles { get; set; } = new List<string>();
}