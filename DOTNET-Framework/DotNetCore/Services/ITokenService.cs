using DotNetCore.Models;

namespace DotNetCore.Services
{
    public interface ITokenService
    {
        string CreateAccessToken(UserAccount user);
    }
}
