using System.Collections.Generic;
using System.Threading.Tasks;
using Zammad.Client.Resources;

namespace Zammad.Client.Services
{
    public interface IGroupService
    {
        IList<Group> GetGroupList();
        IList<Group> GetGroupList(int page, int count);
        Group GetGroup(int id);
        Group CreateGroup(Group group);
        Group UpdateGroup(int id, Group group);
        bool DeleteGroup(int id);

        Task<IList<Group>> GetGroupListAsync();
        Task<IList<Group>> GetGroupListAsync(int page, int count);
        Task<Group> GetGroupAsync(int id);
        Task<Group> CreateGroupAsync(Group group);
        Task<Group> UpdateGroupAsync(int id, Group group);
        Task<bool> DeleteGroupAsync(int id);
    }
}
