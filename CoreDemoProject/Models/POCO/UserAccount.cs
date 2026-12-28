namespace CoreDemoProject.Models.POCO;

/// <summary>
/// Represents a user account and its assigned roles retrieved from the database.
/// </summary>
public sealed class UserAccount
{
    /// <summary>
    /// Gets or sets the unique identifier of the user.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the unique username of the account.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the email address associated with the account.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the BCrypt-hashed password stored for verification.
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the list of role names assigned to the user.
    /// </summary>
    public List<string> Roles { get; set; } = new List<string>();
}