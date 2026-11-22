using System.ComponentModel.DataAnnotations;

namespace KnowledgeBaseCore.Contracts.Auth;

public sealed class RegisterRequest
{
    [Required]
    [StringLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    public string? Bio { get; set; }
}