using System.Collections.Generic;
using System.Threading.Tasks;
using Zammad.Client.Core;
using Zammad.Client.Resources;
using Zammad.Client.Services;

namespace Zammad.Client
{
    public class UserClient : ZammadClient, IUserService
    {
        public UserClient(ZammadAccount account)
            : base(account)
        {

        }

        #region IUserService


        #region Sync

        public User GetUserMe()
        {
            return GetUserMeAsync().GetAwaiter().GetResult();
        }

        public IList<User> GetUserList()
        {
            return GetUserListAsync().GetAwaiter().GetResult();
        }

        public IList<User> GetUserList(int page, int count)
        {
            return GetUserListAsync(page, count).GetAwaiter().GetResult();
        }

        public IList<User> SearchUser(string query, int limit)
        {
            return SearchUserAsync(query, limit).GetAwaiter().GetResult();
        }

        public IList<User> SearchUser(string query, int limit, string sortBy, string orderBy)
        {
            return SearchUserAsync(query, limit, sortBy, orderBy).GetAwaiter().GetResult();
        }

        public User GetUser(int id)
        {
            return GetUserAsync(id).GetAwaiter().GetResult();
        }

        public User CreateUser(User user)
        {
            return CreateUserAsync(user).GetAwaiter().GetResult();
        }

        public User UpdateUser(int id, User user)
        {
            return UpdateUserAsync(id, user).GetAwaiter().GetResult();
        }

        public bool DeleteUser(int id)
        {
            return DeleteUserAsync(id).GetAwaiter().GetResult();
        }

        #endregion

        #region Async

        public Task<User> GetUserMeAsync()
        {
            return GetAsync<User>("/api/v1/users/me");
        }

        public Task<IList<User>> GetUserListAsync()
        {
            return GetAsync<IList<User>>("/api/v1/users");
        }

        public Task<IList<User>> GetUserListAsync(int page, int count)
        {
            return GetAsync<IList<User>>("/api/v1/users", $"page={page}&per_page={count}");
        }

        public Task<IList<User>> SearchUserAsync(string query, int limit)
        {
            return GetAsync<IList<User>>("/api/v1/users/search", $"query={query}&limit={limit}&expand=true");
        }

        public Task<IList<User>> SearchUserAsync(string query, int limit, string sortBy, string orderBy)
        {
            return GetAsync<IList<User>>("/api/v1/users/search", $"query={query}&limit={limit}&expand=true&sort_by={sortBy}&order_by={orderBy}");
        }

        public Task<User> GetUserAsync(int id)
        {
            return GetAsync<User>($"/api/v1/users/{id}");
        }

        public Task<User> CreateUserAsync(User user)
        {
            return PostAsync<User>("/api/v1/users", user);
        }

        public Task<User> UpdateUserAsync(int id, User user)
        {
            return PutAsync<User>($"/api/v1/users/{id}", user);
        }

        public Task<bool> DeleteUserAsync(int id)
        {
            return DeleteAsync<bool>($"/api/v1/users/{id}");
        }

        #endregion


        #endregion
    }
}
