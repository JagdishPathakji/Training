using System.ComponentModel.DataAnnotations;

namespace CoreDemoProject.Models.DTO;

/// <summary>
/// Represents the request payload required to register a new user account.
/// </summary>
public sealed class dtoRegisterRequest
{
    /// <summary>
    /// Gets or sets the unique username for the new account (3 to 100 characters).
    /// </summary>
    [Required(ErrorMessage = "Username is required.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 100 characters.")]
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the valid email address for the account.
    /// </summary>
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [StringLength(255)]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the plain-text password (8 to 128 characters; maximum 72 UTF-8 bytes for BCrypt).
    /// </summary>
    [Required(ErrorMessage = "Password is required.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the requested initial role (Reader or Author only during public registration).
    /// </summary>
    [Required(ErrorMessage = "Choose Reader or Author.")]
    [StringLength(50)]
    public string RequestedRole { get; set; } = string.Empty;
}

/// <summary>
/// Represents the response returned after a successful user registration.
/// </summary>
public sealed class dtoRegisterResponse
{
    /// <summary>
    /// Gets or sets the registration confirmation message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the unique identifier of the newly created user.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the registered username.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the registered email address.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the roles assigned to the new account.
    /// </summary>
    public string[] Roles { get; set; } = Array.Empty<string>();
}