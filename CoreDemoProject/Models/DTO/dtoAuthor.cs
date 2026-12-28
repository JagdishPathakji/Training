namespace CoreDemoProject.Models.DTO;

/// <summary>
/// Represents a registered author in the knowledge base system.
/// </summary>
public sealed class dtoAuthor
{
    /// <summary>
    /// Gets or sets the unique identifier of the author.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the unique username of the author.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the email address associated with the author account.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC timestamp when the author account was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}