using System;
using ServiceStack.DataAnnotations;

namespace KnowledgeBaseCore.Data.Models;

[Alias("USER")]
public sealed class UserRecord
{
    [PrimaryKey]
    [Alias("user_id")]
    public byte[] UserId { get; set; } = Array.Empty<byte>();

    [Alias("username")]
    public string Username { get; set; } = string.Empty;

    [Alias("email")]
    public string Email { get; set; } = string.Empty;

    [Alias("password_hash")]
    public string PasswordHash { get; set; } = string.Empty;

    [Alias("created_at")]
    public DateTime? CreatedAt { get; set; }

    [Alias("bio")]
    public string? Bio { get; set; }
}