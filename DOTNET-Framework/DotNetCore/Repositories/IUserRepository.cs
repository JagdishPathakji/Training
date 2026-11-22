using DotNetCore.Models;

namespace DotNetCore.Repositories
{
    public interface IUserRepository
    {
        UserAccount? FindByUsername(string username);
    }
}
