using System;
using System.Text;
using BCrypt.Net;

namespace KnowledgeBaseCore.Services.Security;

public sealed class BCryptPasswordHashingService
    : IPasswordHashingService
{
    private const int MaximumPasswordBytes = 72;

    public string HashPassword(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        if (Encoding.UTF8.GetByteCount(password) > MaximumPasswordBytes)
        {
            throw new ArgumentException(
                "Password exceeds the supported maximum length.",
                nameof(password));
        }

        return BCrypt.Net.BCrypt.HashPassword(password);
    }

    public bool VerifyPassword(string password, string passwordHash)
    {
        ArgumentNullException.ThrowIfNull(password);

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            return false;
        }

        if (Encoding.UTF8.GetByteCount(password) > MaximumPasswordBytes)
        {
            return false;
        }

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, passwordHash);
        }
        catch (SaltParseException)
        {
            return false;
        }
    }
}