using System.Collections.Generic;
using System.Threading.Tasks;
using Zammad.Client.Core;
using Zammad.Client.Resources;
using Zammad.Client.Services;

namespace Zammad.Client
{
    public class OrganizationClient : ZammadClient, IOrganizationService
    {
        public OrganizationClient(ZammadAccount account)
            : base(account)
        {

        }

        #region IOrganizationService


        #region Sync

        public IList<Organization> GetOrganizationList()
        {
            return GetOrganizationListAsync().GetAwaiter().GetResult();
        }

        public IList<Organization> GetOrganizationList(int page, int count)
        {
            return GetOrganizationListAsync(page, count).GetAwaiter().GetResult();
        }

        public IList<Organization> SearchOrganization(string query, int limit)
        {
            return SearchOrganizationAsync(query, limit).GetAwaiter().GetResult();
        }

        public IList<Organization> SearchOrganization(string query, int limit, string sortBy, string orderBy)
        {
            return SearchOrganizationAsync(query, limit, sortBy, orderBy).GetAwaiter().GetResult();
        }

        public Organization GetOrganization(int id)
        {
            return GetOrganizationAsync(id).GetAwaiter().GetResult();
        }

        public Organization CreateOrganization(Organization organization)
        {
            return CreateOrganizationAsync(organization).GetAwaiter().GetResult();
        }

        public Organization UpdateOrganization(int id, Organization organization)
        {
            return UpdateOrganizationAsync(id, organization).GetAwaiter().GetResult();
        }

        public bool DeleteOrganization(int id)
        {
            return DeleteOrganizationAsync(id).GetAwaiter().GetResult();
        }

        #endregion

        #region Async

        public Task<IList<Organization>> GetOrganizationListAsync()
        {
            return GetAsync<IList<Organization>>("/api/v1/organizations");
        }

        public Task<IList<Organization>> GetOrganizationListAsync(int page, int count)
        {
            return GetAsync<IList<Organization>>("/api/v1/organizations", $"page={page}&per_page={count}");
        }

        public Task<IList<Organization>> SearchOrganizationAsync(string query, int limit)
        {
            return GetAsync<IList<Organization>>("/api/v1/organizations/search", $"query={query}&limit={limit}&expand=true");
        }

        public Task<IList<Organization>> SearchOrganizationAsync(string query, int limit, string sortBy, string orderBy)
        {
            return GetAsync<IList<Organization>>("/api/v1/organizations/search", $"query={query}&limit={limit}&expand=true&sort_by={sortBy}&order_by={orderBy}");
        }

        public Task<Organization> GetOrganizationAsync(int id)
        {
            return GetAsync<Organization>($"/api/v1/organizations/{id}");
        }

        public Task<Organization> CreateOrganizationAsync(Organization organization)
        {
            return PostAsync<Organization>("/api/v1/organizations", organization);
        }

        public Task<Organization> UpdateOrganizationAsync(int id, Organization organization)
        {
            return PutAsync<Organization>($"/api/v1/organizations/{id}", organization);
        }

        public Task<bool> DeleteOrganizationAsync(int id)
        {
            return DeleteAsync<bool>($"/api/v1/organizations/{id}");
        }

        #endregion


        #endregion
    }
}
