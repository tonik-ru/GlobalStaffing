using System.Collections.Generic;
using System.Threading.Tasks;
using Zammad.Client.Core;
using Zammad.Client.Resources;
using Zammad.Client.Services;

namespace Zammad.Client
{
    public class GroupClient : ZammadClient, IGroupService
    {
        public GroupClient(ZammadAccount account)
            : base(account)
        {

        }

        #region IGroupService      


        #region Sync

        public IList<Group> GetGroupList()
        {
            return GetGroupListAsync().GetAwaiter().GetResult();
        }

        public IList<Group> GetGroupList(int page, int count)
        {
            return GetGroupListAsync(page,count).GetAwaiter().GetResult();
        }

        public Group GetGroup(int id)
        {
            return GetGroupAsync(id).GetAwaiter().GetResult();
        }

        public Group CreateGroup(Group group)
        {
            return CreateGroupAsync(group).GetAwaiter().GetResult();
        }

        public Group UpdateGroup(int id, Group group)
        {
            return UpdateGroupAsync(id,group).GetAwaiter().GetResult();
        }

        public bool DeleteGroup(int id)
        {
            return DeleteGroupAsync(id).GetAwaiter().GetResult();
        }

        #endregion

        #region Async

        public Task<IList<Group>> GetGroupListAsync()
        {
            return GetAsync<IList<Group>>("/api/v1/groups");
        }

        public Task<IList<Group>> GetGroupListAsync(int page, int count)
        {
            return GetAsync<IList<Group>>("/api/v1/groups", $"page={page}&per_page={count}");
        }

        public Task<Group> GetGroupAsync(int id)
        {
            return GetAsync<Group>($"/api/v1/groups/{id}");
        }

        public Task<Group> CreateGroupAsync(Group group)
        {
            return PostAsync<Group>("/api/v1/groups", group);
        }

        public Task<Group> UpdateGroupAsync(int id, Group group)
        {
            return PutAsync<Group>($"/api/v1/groups/{id}", group);
        }

        public Task<bool> DeleteGroupAsync(int id)
        {
            return DeleteAsync<bool>($"/api/v1/groups/{id}");
        }

        #endregion


        #endregion
    }
}
