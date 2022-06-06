using System.Collections.Generic;
using System.Threading.Tasks;
using Zammad.Client.Resources;

namespace Zammad.Client.Services
{
    public interface ITagService
    {
        IList<string> GetTagList(string objectName, int objectId);
        IList<Tag> SearchTag(string term);
        bool AddTag(string objectName, int objectId, string tagName);
        bool RemoveTag(string objectName, int objectId, string tagName);
        IList<Tag> GetTagListAdmin();
        bool CreateTagAdmin(Tag tag);
        bool RenameTagAdmin(Tag tag);
        bool DeleteTagAdmin(Tag tag);

        Task<IList<string>> GetTagListAsync(string objectName, int objectId);
        Task<IList<Tag>> SearchTagAsync(string term);
        Task<bool> AddTagAsync(string objectName, int objectId, string tagName);
        Task<bool> RemoveTagAsync(string objectName, int objectId, string tagName);
        Task<IList<Tag>> GetTagListAdminAsync();
        Task<bool> CreateTagAdminAsync(Tag tag);
        Task<bool> RenameTagAdminAsync(Tag tag);
        Task<bool> DeleteTagAdminAsync(Tag tag);
    }
}
