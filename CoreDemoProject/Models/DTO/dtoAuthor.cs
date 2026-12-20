namespace CoreDemoProject.Models.DTO;

/// <summary>
/// Represents a registered author in the knowledge base system.
/// </summary>
public sealed class dtoAuthor
{
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}