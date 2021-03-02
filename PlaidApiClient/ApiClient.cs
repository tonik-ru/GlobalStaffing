using PlaidApiClient.Models;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace PlaidApiClient
{
    public class ApiClient
    {
        private string clientId;
        private string secret;
        private string publicKey;
        private RestClient client;

        public ApiClient(Environment env, string clientId, string secret, string publicKey, WebProxy proxy = null)
        {
            this.clientId = clientId;
            this.secret = secret;
            this.publicKey = publicKey;

            string url = env == Environment.Sandbox ? "https://sandbox.plaid.com"
                : env == Environment.Development ? "https://development.plaid.com"
                : "https://production.plaid.com";

            client = new RestClient(url);
            client.Proxy = proxy;
            client.UseSerializer(() => new JsonNetSerializer());
        }

        public ApiClient(Environment env)
            : this(env, null, null, null, null)
        {

        }

        public ApiClient(Environment env, string publicKey)
            : this(env, null, null, publicKey, null)
        {

        }
        public ApiClient(Environment env, WebProxy proxy)
            : this(env, null, null, null, proxy)
        {

        }

        public ApiClient(Environment env, string clientId, string secret, WebProxy proxy)
            : this(env, clientId, secret, null, proxy)
        {

        }

        protected T CreateRequestWithAuth<T>() where T : IRequestWithAuth, new()
        {
            var r = new T();
            r.client_id = clientId;
            r.secret = secret;
            return r;
        }

        public void AddAuth(IRequestWithAuth req)
        {
            req.client_id = clientId;
            req.secret = secret;
        }

        public ExchangeTokenResponse ExchangeToken(string publicToken)
        {
            var req = new RestRequest("/item/public_token/exchange", Method.POST, DataFormat.Json);

            var r1 = new ExchangeTokenRequest { public_token = publicToken };

            return ExecuteRequest<ExchangeTokenResponse>(req, r1);
        }

        public CreateTokenResponse CreatePublicToken(string accessToken)
        {
            var req = new RestRequest("/item/public_token/create", Method.POST, DataFormat.Json);

            var r1 = new TokenizedRequest { access_token = accessToken};

            return ExecuteRequest<CreateTokenResponse>(req, r1);
        }

        public ListAccountsResponse ListAccounts(string accessToken)
        {
            var req = new RestRequest("/accounts/get", Method.POST, DataFormat.Json);

            var r1 = new TokenizedRequest { access_token = accessToken };

            return ExecuteRequest<ListAccountsResponse>(req, r1);
        }

        public async Task<ListAccountsResponse> ListAccountsAsync(string accessToken)
        {
            var req = new RestRequest("/accounts/get", Method.POST, DataFormat.Json);

            var r1 = new TokenizedRequest { access_token = accessToken };

            return await ExecuteRequestAsync<ListAccountsResponse>(req, r1);
        }

        public ListAccountsResponse GetBalances(string accessToken)
        {
            var req = new RestRequest("/accounts/balance/get", Method.POST, DataFormat.Json);

            var r1 = new TokenizedRequest { access_token = accessToken };

            return ExecuteRequest<ListAccountsResponse>(req, r1);
        }

        public GetInstitutionResponse GetInstitutionById(string institutionId)
        {
            var req = new RestRequest("/institutions/get_by_id", Method.POST, DataFormat.Json);

            var r1 = new GetInstitutionByIdRequest { public_key = publicKey, institution_id = institutionId };

            return ExecuteRequest<GetInstitutionResponse>(req, r1);
        }

        public ListTransactionsResponse ListTransactions(string access_token, DateTime startDate, DateTime endDate, List<string> accountIds = null, int count = 100, int offset = 0)
        {
            var req = new RestRequest("/transactions/get", Method.POST, DataFormat.Json);

            var r1 = new ListTransactionsRequest { access_token = access_token, start_date = startDate, end_date = endDate };
            if (accountIds != null || count != 100 || offset != 0)
                r1.options = new ListTransactionsRequestOptions { account_ids = accountIds, count = count, offset = offset };

            return ExecuteRequest<ListTransactionsResponse>(req, r1);
        }

        public CreateAccessTokenResponse CreateProcessorToken(string access_token, string account_id, string processor)
        {
            var req = new RestRequest("/processor/token/create", Method.POST, DataFormat.Json);

            var r1 = new CreateAccessTokenRequest { access_token = access_token, account_id = account_id, processor = processor };

            return ExecuteRequest<CreateAccessTokenResponse>(req, r1);
        }

        public CreateLinkTokenResponse CreateLinkToken(string clientName, string language, string[] country_codes, LinkTokenUser user, string[] products)
        {
            var req = new RestRequest("/link/token/create", Method.POST, DataFormat.Json);
            var r1 = new CreateLinkTokenRequest { client_name = clientName, language = language, country_codes = country_codes, user = user, products = products };

            return ExecuteRequest<CreateLinkTokenResponse>(req, r1);
        }

        protected T ExecuteRequest<T>(IRestRequest req, object body) where T : new()
        {
            if (body is IRequestWithAuth)
                AddAuth(body as IRequestWithAuth);
            req.AddJsonBody(body);
            return ExecuteRequest<T>(req);
        }

        protected async Task<T> ExecuteRequestAsync<T>(IRestRequest req, object body) where T : new()
        {
            if (body is IRequestWithAuth)
                AddAuth(body as IRequestWithAuth);
            req.AddJsonBody(body);
            return await ExecuteRequestAsync<T>(req);
        }

        protected T ExecuteRequest<T>(IRestRequest req) where T : new()
        {
            var res = client.Execute<T>(req);
            if (res.IsSuccessful)
                return res.Data;

            //var err = client.Deserialize<ErrorResponse>(res);
            //if (err.Data != null)
            //    throw new ApplicationException($"Error code: {err.Data.error_code}, Message: {err.Data.error_message}");
            if (!string.IsNullOrEmpty(res.Content ))
                throw new ApplicationException ($"Response code: {res.StatusCode} {res.Content}");
            throw new ApplicationException($"Response code: {res.StatusCode} {res.Content}");
        }

        protected async Task<T> ExecuteRequestAsync<T>(IRestRequest req) where T : new()
        {
            var res = await client.ExecuteTaskAsync<T>(req);
            if (res.IsSuccessful)
                return res.Data;

            //var err = client.Deserialize<ErrorResponse>(res);
            //if (err.Data != null)
            //    throw new ApplicationException($"Error code: {err.Data.error_code}, Message: {err.Data.error_message}");
            var listAccount =  res.Data as ListAccountsResponse; 
            if (listAccount == null)
                throw new ApplicationException($"Response code: {res.StatusCode} {res.Content}");
            else
                throw new ApplicationException($"Response code: {res.StatusCode}  Request ID: {listAccount.request_id} Item ID: {listAccount.item?.item_id}  {res.Content}");

        }
    }
}