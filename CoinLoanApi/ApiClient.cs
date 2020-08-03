using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using CoinLoanApi.Models;
using RestSharp;
using RestSharp.Authenticators;

namespace CoinLoanApi
{
    public class ApiClient
    {
        private RestClient client;
        private string accessKey;
        private string secretKey;
        public NetworkCredential credential;

        public ApiClient(string accessKey, string secretKey, string username = null, string password = null)
        {
            this.accessKey = accessKey;
            this.secretKey = secretKey;
            //client = new RestClient("https://cl-staging-app.itsg.io");
            client = new RestClient("https://app.coinloan.io");
            credential = new NetworkCredential(username, password);
            client.Authenticator = new HmacAuthenticator(accessKey, secretKey, username, password);
        }

        protected async Task<T> ExecuteRequestAsync<T>(IRestRequest req) where T : new()
        {
            if (credential != null) req.Credentials = credential;
            var res = await client.ExecuteTaskAsync<T>(req).ConfigureAwait(false);
            if (res.IsSuccessful)
                return res.Data;
            if (res.ErrorException != null)
            {
                throw new Exception("Error on calling CoinLoan Api", res.ErrorException);
            }
            var errRes = client.Deserialize<ErrorResponse>(res);
            if (errRes?.Data?.error?.code != null)
                throw new Exception("Error on CoinLoan API call: " + errRes.Data.error.code);

            throw new ApplicationException($"Response code: {res.StatusCode} {res.Content}");
        }

        protected async Task<string> ExecuteRequestAsync(IRestRequest req)
        {
            if (credential != null) req.Credentials = credential;
            var res = await client.ExecuteTaskAsync(req).ConfigureAwait(false);
            if (res.IsSuccessful)
                return res.Content;
            if (res.ErrorException != null)
            {
                throw new Exception("Error on calling CoinLoan Api", res.ErrorException);
            }
            var errRes = client.Deserialize<ErrorResponse>(res);
            if (errRes?.Data?.error?.code != null)
                throw new Exception("Error on CoinLoan API call: " + errRes.Data.error.code);

            throw new ApplicationException($"Response code: {res.StatusCode} {res.Content}");
        }

        public async Task<AccountList> GetAccountList(string currency = null, string sub_id = null, int pageNum = 0, int pageSize = 0)
        {
            var req = new RestRequest("/integration/interest-account", Method.GET, DataFormat.Json);
            if (pageNum > 0) req.AddQueryParameter("page", pageNum.ToString());
            if (pageSize > 0) req.AddQueryParameter("page_size", pageSize.ToString());
            if (!string.IsNullOrEmpty(currency)) req.AddQueryParameter("currency", currency.ToLower());
            if (!string.IsNullOrEmpty(sub_id)) req.AddQueryParameter("sub_id", sub_id);
            var res = await ExecuteRequestAsync<AccountList>(req).ConfigureAwait(false);
            return res;
        }

        public async Task<Account> GetAccount(string account_id)
        {
            var req = new RestRequest("/integration/interest-account/" + account_id, Method.GET, DataFormat.Json);
            var res = await ExecuteRequestAsync<Account>(req).ConfigureAwait(false);
            return res;
        }

        public async Task<TransactionList> GetTransactionList(string account_id = null, string currency = null, string sub_id = null, string type = null, string status = null, DateTime? dtMin = null, DateTime? dtMax = null, int pageNum = 0, int pageSize = 0)
        {
            var req = new RestRequest("/integration/interest-account/transactions", Method.GET, DataFormat.Json);
            if (pageNum > 0) req.AddQueryParameter("page", pageNum.ToString());
            if (pageSize > 0) req.AddQueryParameter("page_size", pageSize.ToString());
            if (!string.IsNullOrEmpty(currency)) req.AddQueryParameter("currency", currency.ToLower());
            if (!string.IsNullOrEmpty(sub_id)) req.AddQueryParameter("sub_id", sub_id);
            if (!string.IsNullOrEmpty(account_id)) req.AddQueryParameter("account_id", account_id);
            if (!string.IsNullOrEmpty(type)) req.AddQueryParameter("type", type);
            if (!string.IsNullOrEmpty(status)) req.AddQueryParameter("status", status);
            if (dtMin != null) req.AddQueryParameter("date_min", dtMin.Value.ToString("dd.MM.yyyy"));
            if (dtMax != null) req.AddQueryParameter("date_max", dtMax.Value.ToString("dd.MM.yyyy"));
            var res = await ExecuteRequestAsync<TransactionList>(req).ConfigureAwait(false);
            return res;
        }

        public async Task<Transaction> GetTransaction(string transaction_id)
        {
            var req = new RestRequest("/integration/interest-account/transaction/" + transaction_id, Method.GET, DataFormat.Json);
            var res = await ExecuteRequestAsync<Transaction>(req).ConfigureAwait(false);
            return res;
        }

        public async Task<string> CreateAccount(string sub_id, string curr)
        {
            var req = new RestRequest("/integration/interest-account/create", Method.POST, DataFormat.Json);
            var currency = curr.ToLower();
            req.AddJsonBody(new { sub_id, currency});
            var res = await ExecuteRequestAsync<CreateAccountResponse>(req).ConfigureAwait(false);
            return res.account_id;
        }

        public async Task CancelTransaction(string transaction_id)
        {
            var req = new RestRequest("/integration/interest-account/withdrawal/cancel", Method.POST, DataFormat.Json);
            req.AddJsonBody(new { transaction_id });
            var res = await ExecuteRequestAsync<EmptyResponse>(req).ConfigureAwait(false);
        }

        public async Task<string> Deposit(string account_id, decimal amnt)
        {
            var req = new RestRequest("/integration/interest-account/deposit", Method.POST, DataFormat.Json);
            string amount = amnt.ToString("F8",System.Globalization.CultureInfo.GetCultureInfo("en-US"));
            req.AddJsonBody(new { account_id, amount });
            var res = await ExecuteRequestAsync<NewTransactionResponse>(req).ConfigureAwait(false);
            return res.transaction_id;
        }

        public async Task<string> Withdrawal(string account_id, decimal amnt)
        {
            var req = new RestRequest("/integration/interest-account/withdrawal", Method.POST, DataFormat.Json);
            string amount = amnt.ToString("F8", System.Globalization.CultureInfo.GetCultureInfo("en-US"));
            req.AddJsonBody(new { account_id, amount });
            var res = await ExecuteRequestAsync<NewTransactionResponse>(req).ConfigureAwait(false);
            return res.transaction_id;
        }

        public async Task<List<PaymentHistory>> PaymentList()
        {
            var req = new RestRequest("/integration/wallet/payments", Method.GET, DataFormat.Json);
            var res = await ExecuteRequestAsync<PaymentHistoryResponse>(req).ConfigureAwait(false);
            return res.records;
        }

        public async Task<string> DepositAddress(string currency)
        {
            var req = new RestRequest("/integration/wallet/deposit/" + currency.ToLower(), Method.GET, DataFormat.Json);
            var res = await ExecuteRequestAsync<DepositAddressResponse>(req).ConfigureAwait(false);
            return res.deposit_address;
        }

        public async Task<string> PaymentWithdrawal(string wallet, decimal amount, string curr)
        {
            var req = new RestRequest("/integration/wallet/withdrawal", Method.POST, DataFormat.Json);
            var recipient_details = new { wallet_address = wallet };
            var currency = curr.ToLower();
            req.AddJsonBody(new { amount, currency, recipient_details });
            var res = await ExecuteRequestAsync<PaymentWithdrawalResponse>(req).ConfigureAwait(false);
            return res.payment_id;
        }

        public async Task<Dictionary<string, decimal>> Balances()
        {
            var req = new RestRequest("/integration/wallet/balances", Method.GET, DataFormat.Json);
            var res = await ExecuteRequestAsync(req).ConfigureAwait(false);
            var ro = Newtonsoft.Json.JsonConvert.DeserializeObject(res);
            return null;
        }
    }
}
