namespace KnowledgeBaseCore.Contracts.MinimalApiDemo;

public sealed class MinimalUserLookupResponse
{
    public string Username { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public DateTime? CreatedAt { get; set; }
}