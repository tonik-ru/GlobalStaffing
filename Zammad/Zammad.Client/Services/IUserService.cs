using System.Collections.Generic;
using System.Threading.Tasks;
using Zammad.Client.Resources;

namespace Zammad.Client.Services
{
    public interface IUserService
    {
        User GetUserMe();
        IList<User> GetUserList();
        IList<User> GetUserList(int page, int count);
        IList<User> SearchUser(string query, int limit);
        IList<User> SearchUser(string query, int limit, string sortBy, string orderBy);
        User GetUser(int id);
        User CreateUser(User user);
        User UpdateUser(int id, User user);
        bool DeleteUser(int id);

        Task<User> GetUserMeAsync();
        Task<IList<User>> GetUserListAsync();
        Task<IList<User>> GetUserListAsync(int page, int count);
        Task<IList<User>> SearchUserAsync(string query, int limit);
        Task<IList<User>> SearchUserAsync(string query, int limit, string sortBy, string orderBy);
        Task<User> GetUserAsync(int id);
        Task<User> CreateUserAsync(User user);
        Task<User> UpdateUserAsync(int id, User user);
        Task<bool> DeleteUserAsync(int id);
    }
}
