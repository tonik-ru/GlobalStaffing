using System.Collections.Generic;
using System.Threading.Tasks;
using Zammad.Client.Resources;

namespace Zammad.Client.Services
{
    public interface IOrganizationService
    {
        IList<Organization> GetOrganizationList();
        IList<Organization> GetOrganizationList(int page, int count);
        IList<Organization> SearchOrganization(string query, int limit);
        IList<Organization> SearchOrganization(string query, int limit, string sortBy, string orderBy);
        Organization GetOrganization(int id);
        Organization CreateOrganization(Organization organization);
        Organization UpdateOrganization(int id, Organization organization);
        bool DeleteOrganization(int id);

        Task<IList<Organization>> GetOrganizationListAsync();
        Task<IList<Organization>> GetOrganizationListAsync(int page, int count);
        Task<IList<Organization>> SearchOrganizationAsync(string query, int limit);
        Task<IList<Organization>> SearchOrganizationAsync(string query, int limit, string sortBy, string orderBy);
        Task<Organization> GetOrganizationAsync(int id);
        Task<Organization> CreateOrganizationAsync(Organization organization);
        Task<Organization> UpdateOrganizationAsync(int id, Organization organization);
        Task<bool> DeleteOrganizationAsync(int id);
    }
}
