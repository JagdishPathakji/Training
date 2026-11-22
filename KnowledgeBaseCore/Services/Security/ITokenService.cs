using System.Collections.Generic;

namespace KnowledgeBaseCore.Services.Security;

public interface ITokenService
{
    string CreateAccessToken(
        string userId,
        string username,
        IEnumerable<string> roles);
}