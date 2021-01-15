using RestSharp;
using SendWyreApi.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SendWyreApi
{
    public class ApiClient
    {
        private RestClient client;
        private string accessKey;
        private string secretKey;

        public ApiClient(string accessKey, string secretKey)
        {
            this.accessKey = accessKey;
            this.secretKey = secretKey;
            client = new RestClient("https://api.sendwyre.com");
            client.Authenticator = new HmacAuthenticator(accessKey, secretKey);
        }
        protected async Task<T> ExecuteRequestAsync<T>(IRestRequest req) where T : new()
        {
            var res = await client.ExecuteTaskAsync<T>(req).ConfigureAwait(false);
            if (res.IsSuccessful)
                return res.Data;
            if (res.ErrorException != null)
            {
                throw new Exception("Error on calling SendWyre Api", res.ErrorException);
            }
            var errRes = client.Deserialize<ErrorResponse>(res);
            if (errRes?.Data?.errorCode != null)
                throw new Exception("Error on SendWyre API call: " + errRes.Data.errorCode);

            throw new ApplicationException($"Response code: {res.StatusCode} {res.Content}");
        }

        protected async Task<string> ExecuteRequestAsync(IRestRequest req)
        {
            var res = await client.ExecuteTaskAsync(req).ConfigureAwait(false);
            if (res.IsSuccessful)
                return res.Content;
            if (res.ErrorException != null)
            {
                throw new Exception("Error on calling SendWyre Api", res.ErrorException);
            }
            var errRes = client.Deserialize<ErrorResponse>(res);
            if (errRes?.Data?.errorCode != null)
                throw new Exception("Error on SendWyre API call: " + errRes.Data.errorCode);

            throw new ApplicationException($"Response code: {res.StatusCode} {res.Content}");
        }

        public async Task<string> GetAccount()
        {
            var req = new RestRequest("/v2/account", Method.GET, DataFormat.Json);
            var res = await ExecuteRequestAsync(req).ConfigureAwait(false);
            return res;
        }

        public async Task<WalletList> GetWallets()
        {
            var req = new RestRequest("/v2/wallets", Method.GET, DataFormat.Json);
            var res = await ExecuteRequestAsync<WalletList>(req).ConfigureAwait(false);
            return res;
        }
        public async Task<string> GetWalletsRaw()
        {
            var req = new RestRequest("/v2/wallets", Method.GET, DataFormat.Json);
            var res = await ExecuteRequestAsync(req).ConfigureAwait(false);
            return res;
        }

        public async Task<string> CreateSavingsWallet(string name, string callbackUrl, string notes)
        {
            var req = new RestRequest("/v2/wallets", Method.POST, DataFormat.Json);
            var type = "SAVINGS";
            if (!string.IsNullOrEmpty(callbackUrl))
                req.AddJsonBody(new { type, name, callbackUrl, notes });
            else
                req.AddJsonBody(new { type, name, notes });
            var res = await ExecuteRequestAsync(req).ConfigureAwait(false);
            return res;

        }
        public async Task<Wallet> GetWallet(string walletID)
        {
            var req = new RestRequest("/v2/wallet/"+walletID, Method.GET, DataFormat.Json);
            var res = await ExecuteRequestAsync<Wallet>(req).ConfigureAwait(false);
            return res;
        }

        public async Task<TransferList> GetTransfers()
        {
            var req = new RestRequest("/v3/transfers", Method.GET, DataFormat.Json);
            req.AddQueryParameter("limit", "100");
            req.AddQueryParameter("offset", "1");
            var res = await ExecuteRequestAsync<TransferList>(req).ConfigureAwait(false);
            return res;
        }

        public async Task<Dictionary<string,decimal>> GetExchangeRates()
        {
            var req = new RestRequest("/v3/rates", Method.GET, DataFormat.Json);
            req.AddQueryParameter("as", "MULTIPLIER");
            var res = await ExecuteRequestAsync<Dictionary<string, decimal>>(req).ConfigureAwait(false);
            return res;
        }

        public async Task<Transfer> CreateTransfer(string source, decimal sourceAmount, string sourceCurrency, string dest, decimal destAmount, string destCurrency,
            bool autoConfirm, string customId, bool amountIncludesFees, bool preview)
        {
            if (sourceAmount > 0 && destAmount > 0) throw new Exception("Only one amount should be used source or dest");
            var req = new RestRequest("/v3/transfers", Method.POST, DataFormat.Json);
            if (sourceAmount > 0 && destAmount == 0)
                req.AddJsonBody(new { source, sourceAmount, sourceCurrency, dest, destCurrency, autoConfirm, customId, amountIncludesFees, preview});
            else if (sourceAmount == 0 && destAmount >= 0)
                req.AddJsonBody(new { source, sourceCurrency, dest, destAmount, destCurrency, autoConfirm, customId, amountIncludesFees, preview});
            var res = await ExecuteRequestAsync<Transfer>(req).ConfigureAwait(false);
            return res;
        }

        public async Task<Transfer> CreateTransfer(string source, decimal sourceAmount, string sourceCurrency, string dest, decimal destAmount, string destCurrency,
            string message, string notifyUrl, bool autoConfirm, string customId, bool amountIncludesFees, bool preview, bool muteMessages)
        {
            if (sourceAmount > 0 && destAmount > 0) throw new Exception("Only one amount should be used source or dest");
            var req = new RestRequest("/v3/transfers", Method.POST, DataFormat.Json);
            if (sourceAmount > 0 && destAmount == 0)
                req.AddJsonBody(new { source, sourceAmount, sourceCurrency, dest, destCurrency, message, notifyUrl, autoConfirm, customId, amountIncludesFees, preview, muteMessages });
            else if (sourceAmount == 0 && destAmount >= 0)
                req.AddJsonBody(new { source, sourceCurrency, dest, destAmount, destCurrency, message, notifyUrl, autoConfirm, customId, amountIncludesFees, preview, muteMessages });
            var res = await ExecuteRequestAsync<Transfer>(req).ConfigureAwait(false);
            return res;
        }

        public async Task<Transfer> GetTransfer(string transferId)
        {
            var req = new RestRequest("/v3/transfers/" + transferId, Method.GET, DataFormat.Json);
            var res = await ExecuteRequestAsync<Transfer>(req).ConfigureAwait(false);
            return res;
        }

        //public async Task<string> ConfirmTransfer()
        //{
        //}
    }
}
