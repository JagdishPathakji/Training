namespace KnowledgeBaseCore.Contracts.Auth;

public sealed class RegisterResponse
{
    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public DateTime? CreatedAt { get; set; }

    public string? Bio { get; set; }
}