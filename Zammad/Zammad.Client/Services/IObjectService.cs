using System.Collections.Generic;
using System.Threading.Tasks;
using Zammad.Client.Resources;

namespace Zammad.Client.Services
{
    public interface IObjectService
    {
        IList<Object> GetObjectList();
        Object GetObject(int id);
        Object CreateObject(Object @object);
        Object UpdateObject(int id, Object @object);
        bool ExecuteMigration();

        Task<IList<Object>> GetObjectListAsync();
        Task<Object> GetObjectAsync(int id);
        Task<Object> CreateObjectAsync(Object @object);
        Task<Object> UpdateObjectAsync(int id, Object @object);
        Task<bool> ExecuteMigrationAsync();
    }
}
