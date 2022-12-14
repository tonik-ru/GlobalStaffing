using LithicApi.Model;
using Newtonsoft.Json.Serialization;
using RestSharp;
using RestSharp.Serializers.NewtonsoftJson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.UI;

namespace LithicApi
{
    public class PagedResponseResult<T> where T : IPagedResponse, new()
    {
        private ApiClient _client;
        private RestRequest _request;
        private T _curData;

        public T CurData { get { return _curData; } }

        public PagedResponseResult(ApiClient client, RestRequest request, T lastResult)
        {
            _client = client;
            _request = request;
            _curData = lastResult;
        }

        public async Task<bool> Read()
        {
            if (_curData != null && _curData.Page >= _curData.TotalPages) return false;

            int pageNum = (_curData?.Page ?? 0) + 1;
            _request.AddQueryParameter("page", $"{pageNum}");
            _curData = await _client.ExecuteRequest<T>(_request).ConfigureAwait(false);
            return true;
        }
    }

    public class ApiClient
    {
        private RestClient _client;

        public ApiClient(string apiKey, EnvironmentType env = EnvironmentType.Production)
        {
            var url = env == EnvironmentType.Production ? "https://api.lithic.com" : "https://sandbox.lithic.com";
            _client = new RestClient(url);
            _client.UseSerializer(() =>
            {
                var jss = new Newtonsoft.Json.JsonSerializerSettings
                {
                    ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
                    NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore
                };
                jss.Converters.Add(new Newtonsoft.Json.Converters.StringEnumConverter());
                var js = new JsonNetSerializer(jss);
                return js;
            }
            );
            _client.AddDefaultHeader("Authorization", apiKey);
        }

        public async Task<PagedResponseResult<AuthRuleResponse>> ListAuthRules(int pageSize)
        {
            var req = new RestRequest($"/v1/auth_rules");
            req.AddQueryParameter("page_size", $"{pageSize}");
            var res = await ExecuteRequest<AuthRuleResponse>(req).ConfigureAwait(false);
            return new PagedResponseResult<AuthRuleResponse>(this, req, res);
        }

        public Task<object> CreateAuthRule(CreateAuthRuleRequest r)
        {
            var req = new RestRequest($"/v1/auth_rules", Method.POST);
            return ExecuteRequest<object>(req, r);
        }

        public async Task<PagedResponseResult<AccountResponse>> ListAccountsV2(int pageSize, DateTime startDate, DateTime endDate)
        {
            var req = new RestRequest($"/v1/accounts");
            req.AddQueryParameter("page_size", $"{pageSize}");
            req.AddQueryParameter("begin", $"{startDate:yyyy-MM-dd}");
            req.AddQueryParameter("end", $"{endDate:yyyy-MM-dd}");
            var res = await ExecuteRequest<AccountResponse>(req).ConfigureAwait(false);
            return new PagedResponseResult<AccountResponse>(this, req, res);
        }


        public Task<AccountResponse> ListAccounts(int page, int pageSize, DateTime startDate, DateTime endDate)
        {
            var req = new RestRequest($"/v1/accounts");
            req.AddQueryParameter("page", $"{page}");
            req.AddQueryParameter("page_size", $"{pageSize}");
            req.AddQueryParameter("begin", $"{startDate:yyyy-MM-dd}");
            req.AddQueryParameter("end", $"{endDate:yyyy-MM-dd}");
            return ExecuteRequest<AccountResponse>(req);
        }

        public Task<AccountInfo> GetAccount(string accountToken)
        {
            var req = new RestRequest($"/v1/accounts/{accountToken}");
            return ExecuteRequest<AccountInfo>(req);
        }

        public Task<AccountInfo> UpdateAccount(string accountToken, SpendLimit spendLimit, AddressObject address)
        {
            var req = new RestRequest($"/v1/accounts/{accountToken}", Method.POST);
            var dict = new Dictionary<string, object>();
            if (spendLimit.Daily > -1)
                dict.Add("daily", spendLimit.Daily);
            if (spendLimit.Lifetime > -1)
                dict.Add("lifetime", spendLimit.Lifetime);
            if (spendLimit.Monthly > -1)
                dict.Add("monthly", spendLimit.Monthly);
            dict.AddIfNotEmpty("verification_address", address);

            return ExecuteRequest<AccountInfo>(req, dict);
        }

        public Task<CreateAccountHolderResponse> CreateAccountHolder(CreateAccountHolderKYCRequest r)
        {
            var req = new RestRequest($"/v1/account_holders", Method.POST);
            return ExecuteRequest<CreateAccountHolderResponse>(req, r);
        }

        public Task<CreateAccountHolderResponse> CreateAccountHolder(CreateAccountHolderKYBRequest r)
        {
            var req = new RestRequest($"/v1/account_holders", Method.POST);
            return ExecuteRequest<CreateAccountHolderResponse>(req, r);
        }

        public Task<AccountHolderDocumentInfo> InitiateAccountHolderDocumentUpload(string accountHolderToken, DocumentType docType)
        {
            var req = new RestRequest($"/v1/account_holders/{accountHolderToken}/documents", Method.POST);
            var r = new { document_type = docType };
            return ExecuteRequest<AccountHolderDocumentInfo>(req, r);
        }

        public Task<AccountHolderDocumentInfo> GetAccountHolderDocumentUploads(string accountHolderToken)
        {
            var req = new RestRequest($"/v1/account_holders/{accountHolderToken}/documents");
            return ExecuteRequest<AccountHolderDocumentInfo>(req);
        }

        public Task<ListCardsReponse> ListCards(string accountToken, int page, int pageSize, DateTime startDate, DateTime endDate)
        {
            var req = new RestRequest($"/v1/card");
            req.AddQueryParameter("page", $"{page}");
            req.AddQueryParameter("page_size", $"{pageSize}");
            req.AddQueryParameter("begin", $"{startDate:yyyy-MM-dd}");
            req.AddQueryParameter("end", $"{endDate:yyyy-MM-dd}");
            if (!string.IsNullOrEmpty(accountToken))
                req.AddQueryParameter("account_token", accountToken);

            return ExecuteRequest<ListCardsReponse>(req);
        }

        public Task<CardInfo> GetCard(string cardToken)
        {
            var req = new RestRequest($"/v1/cards/{cardToken}");
            return ExecuteRequest<CardInfo>(req);
        }

        public Task<CardInfo> UpdateCard(string accountToken, string cardToken, string fundingToken, string memo, int spendLimit, SpendLimitDuration spendLimitDuration, string authRuleToken, CardState? state, string pin)
        {
            var req = new RestRequest($"/v1/cards/{cardToken}", Method.PATCH);
            var dict = new Dictionary<string, object>();
            dict.AddIfNotEmpty("account_token", accountToken);
            dict.AddIfNotEmpty("funding_token", fundingToken);
            dict.AddIfNotEmpty("memo", memo);
            dict.AddIfNotEmpty("spend_limit", spendLimit);
            dict.AddIfNotEmpty("spend_limit_duration", spendLimitDuration);
            dict.AddIfNotEmpty("auth_rule_token", authRuleToken);
            dict.AddIfNotEmpty("state", state);
            dict.AddIfNotEmpty("pin", pin);

            return ExecuteRequest<CardInfo>(req, dict);
        }

        public Task<CardInfo> CreateCard(CreateCardRequest r)
        {
            var req = new RestRequest($"/v1/cards", Method.POST);
            var dict = new Dictionary<string, object>();
            dict.AddIfNotEmpty("account_token", r.AccountToken);
            dict.AddIfNotEmpty("funding_token", r.FundingToken);
            dict.AddIfNotEmpty("type", r.Type);
            dict.AddIfNotEmpty("memo", r.Memo);
            dict.AddIfNotEmpty("spend_limit", r.SpendLimit);
            dict.AddIfNotEmpty("spend_limit_duration", r.SpendLimitDuration);
            dict.AddIfNotEmpty("auth_rule_token", r.AuthRuleToken);
            dict.AddIfNotEmpty("state", r.State);
            dict.AddIfNotEmpty("pin", r.Pin);

            return ExecuteRequest<CardInfo>(req, dict);
        }

        public Task<ListFundingSourcesResponse> ListFundingSources()
        {
            var req = new RestRequest($"/v1/funding_sources");
            return ExecuteRequest<ListFundingSourcesResponse>(req);
        }

        public Task<FundingSource> AddPlaidFundingSource(string accountToken, string processorToken)
        {
            var req = new RestRequest($"/v1/funding_sources", Method.POST);
            var dict = new Dictionary<string, object>();
            dict.AddIfNotEmpty("validation_method", "PLAID");
            dict.AddIfNotEmpty("account_token", accountToken);
            dict.AddIfNotEmpty("processor_token", processorToken);
            return ExecuteRequest<FundingSource>(req, dict);
        }

        public Task<FundingSource> AddBankFundingSource(string accountName, string accountNumber, string accountToken, string routingNumber)
        {
            var req = new RestRequest($"/v1/funding_sources", Method.POST);
            var dict = new Dictionary<string, object>();
            dict.AddIfNotEmpty("validation_method", "BANK");
            dict.AddIfNotEmpty("account_name", accountName);
            dict.AddIfNotEmpty("account_number", accountNumber);
            dict.AddIfNotEmpty("account_token", accountToken);
            dict.AddIfNotEmpty("routing_number", routingNumber);
            return ExecuteRequest<FundingSource>(req, dict);
        }

        public Task<FundingSource> VerifyBankAccount(string fundingSourceToken, string accountToken, int[] deposits)
        {
            var req = new RestRequest($"/v1/funding_sources/{fundingSourceToken}/verify", Method.POST);
            var dict = new Dictionary<string, object>();
            dict.AddIfNotEmpty("account_token", accountToken);
            dict.AddIfNotEmpty("micro_deposits", deposits);
            return ExecuteRequest<FundingSource>(req, dict);
        }

        public Task<ListTransactionsReponse> ListTransactions(string accountToken, string cardToken, TransactionResult? result, DateTime startDate, DateTime endDate, int page, int pageSize)
        {
            var req = new RestRequest($"/v1/transactions");
            req.AddQueryParameter("account_token", accountToken);
            req.AddQueryParameter("card_token", cardToken);
            req.AddQueryParameter("page", $"{page}");
            req.AddQueryParameter("page_size", $"{pageSize}");
            req.AddQueryParameter("begin", $"{startDate:yyyy-MM-dd}");
            req.AddQueryParameter("end", $"{endDate:yyyy-MM-dd}");
            if (result != null)
                req.AddQueryParameter("result", $"{result}");

            return ExecuteRequest<ListTransactionsReponse>(req);
        }

        public Task<Transaction> GetTransaction(string transactionToken)
        {
            var req = new RestRequest($"/v1/transactions/{transactionToken}");
            return ExecuteRequest<Transaction>(req);
        }

        public async Task<T> ExecuteRequest<T>(IRestRequest req, object body = null) where T : new()
        {
            if (body != null)
                req.AddJsonBody(body);
            var res = await _client.ExecuteAsync<T>(req).ConfigureAwait(false);
            if (res.IsSuccessful)
                return res.Data;

            var err = _client.Deserialize<ErrorResponse>(res);
            if (err.Data?.Message != null)
                throw new ApplicationException($"Message: {err.Data.Message}");
            throw new ApplicationException(res.Content);
        }
    }
}