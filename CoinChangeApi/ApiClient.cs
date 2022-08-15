using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace CoinChangeApi
{
    public class ApiClient
    {
        private string apiKey; //8h5uY0k1UnRZ    production test: t1H8Gdojvjsk
        private string prefix;
        private Uri baseUri;
//        public ApiClient(string baseUrl = "https://api-gateway.coinchangetest.io", string apiKey = "8h5uY0k1UnRZ")
        public ApiClient(string baseUrl = "https://api-gateway.coinchange.io", string apiKey = "t1H8Gdojvjsk")
        {
            prefix = "/api/yaas/v1";
            this.apiKey = apiKey;
            baseUri = new Uri(baseUrl);
        }
        protected HttpClient Client
        {
            get
            {
                var c = new HttpClient();
                c.BaseAddress = baseUri;
                c.DefaultRequestHeaders.Add("apikey", apiKey);
                return c;
            }
        }

        public async Task<List<CoinChangeApi.Model.Asset>> GetAssetsAsync()
        {
            using (var c = Client)
            {
                var resp = await c.GetStringAsync(prefix + "/assets/").ConfigureAwait(false);
                var assets = JsonConvert.DeserializeObject<List<Model.Asset>>(resp);
                return assets;
            }
        }

        public async Task<List<Model.Product>> GetProductsAsync()
        {
            using (var c = Client)
            {
                var resp = await c.GetStringAsync(prefix + "/products/").ConfigureAwait(false);
                var products = JsonConvert.DeserializeObject<List<Model.Product>>(resp);
                return products;
            }
        }
        public async Task<List<Model.WithdrawalWallet>> GetDepositAddressAsync(string asset_id)
        {
            using (var c = Client)
            {
                var resp = await c.GetStringAsync(prefix + "/organization/wallets/deposit/?asset_id=" + asset_id).ConfigureAwait(false);
                var list = JsonConvert.DeserializeObject<List<Model.WithdrawalWallet>>(resp);
                return list;
            }
        }

        public async Task<List<Model.WithdrawalWallet>> GetWithdrawalAddressAsync()
        {
            using (var c = Client)
            {
                var resp = await c.GetStringAsync(prefix + "/organization/wallets/withdrawal/").ConfigureAwait(false);
                var list = JsonConvert.DeserializeObject<List<Model.WithdrawalWallet>>(resp);
                return list;
            }
        }

        public async Task<List<Model.Balance>> GetBalancesAsync()
        {
            using (var c = Client)
            {
                var resp = await c.GetStringAsync(prefix + "/organization/balances/").ConfigureAwait(false);
                var list = JsonConvert.DeserializeObject<List<Model.Balance>>(resp);
                return list;
            }
        }

        public async Task<Model.Transaction> WithdrawAsync(Model.CreateWithdrawRequest req)//string asset_id, decimal amount, string destination_address, string external_tx_id)
        {
            using (var c = Client)
            {
                var content = new StringContent(JsonConvert.SerializeObject(req), Encoding.UTF8, "application/json");
                var resp = await c.PostAsync(prefix + "/organization/transactions/withdraw/", content).ConfigureAwait(false);
                if (resp.IsSuccessStatusCode)
                {
                    var tx = JsonConvert.DeserializeObject<Model.Transaction>(await resp.Content.ReadAsStringAsync().ConfigureAwait(false));
                    return tx;
                }
                var err = JsonConvert.DeserializeObject<Model.ErrorMsg>(await resp.Content.ReadAsStringAsync().ConfigureAwait(false));
                throw new Exception(err.error_details.FirstOrDefault(x => !string.IsNullOrEmpty(x.message))?.message);
            }
        }

        public async Task<List<Model.Transaction>> GetTransactionsAsync(string transaction_id = null)
        {
            var p = string.IsNullOrEmpty(transaction_id) ? "" : "?transaction_id=" + transaction_id;
            using (var c = Client)
            {
                var resp = await c.GetStringAsync(prefix + "/organization/transactions/" + p).ConfigureAwait(false);
                var list = JsonConvert.DeserializeObject<List<Model.Transaction>>(resp);
                return list;
            }
        }
        public async Task<List<Model.Client>> GetClientsAsync()
        {
            using (var c = Client)
            {
                var resp = await c.GetStringAsync(prefix + "/earn_clients/").ConfigureAwait(false);
                var list = JsonConvert.DeserializeObject<List<Model.Client>>(resp);
                return list;
            }
        }

        public async Task CreateClientAsync(Model.CreateClientRequest req)
        {
            using (var c = Client)
            {
                var content = new StringContent(JsonConvert.SerializeObject(req), Encoding.UTF8, "application/json");
                var resp = await c.PostAsync(prefix + "/earn_clients/", content).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                {
                    var err = JsonConvert.DeserializeObject<Model.CreateClientErrorMsg>(await resp.Content.ReadAsStringAsync().ConfigureAwait(false));
                    throw new Exception(err.error_details[0].message);
                }
            }
        }

        public async Task<List<Model.Transaction>> GetClientTransactionsAsync(string client_id)
        {
            using (var c = Client)
            {
                var resp = await c.GetStringAsync(prefix + "/earn_clients/transactions/?client_id=" + client_id).ConfigureAwait(false);
                var list = JsonConvert.DeserializeObject<List<Model.Transaction>>(resp);
                return list;
            }
        }

        public async Task<Model.Transaction> ClientWithdrawAsync(Model.CreateClientWithdrawalRequest req)
        {
            using (var c=Client)
            {
                var content = new StringContent(JsonConvert.SerializeObject(req), Encoding.UTF8, "application/json");
                var resp = await c.PostAsync(prefix + "/earn_clients/transactions/withdraw/", content).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                {
                    var err = JsonConvert.DeserializeObject<List<Model.ErrorMsg>>(await resp.Content.ReadAsStringAsync().ConfigureAwait(false));
                    throw new Exception(err.FirstOrDefault ()?.error_details.FirstOrDefault(x => !string.IsNullOrEmpty(x.message))?.message);
                }
                var tx = JsonConvert.DeserializeObject<Model.Transaction>(await resp.Content.ReadAsStringAsync().ConfigureAwait(false));
                return tx;
            }
        }

        public async Task<List<Model.Balance>> GetClientBalancesAsync(string client_id)
        {
            using (var c = Client)
            {
                var resp = await c.GetStringAsync(prefix + "/earn_clients/balances/?client_id=" + client_id ).ConfigureAwait(false);
                var list = JsonConvert.DeserializeObject<List<Model.Balance>>(resp);
                return list;
            }
        }
        public async Task<List<Model.WithdrawalWallet>> GetClientDepositAddressAsync(string client_id, string asset_id)
        {
            using (var c = Client)
            {
                var resp = await c.GetStringAsync(prefix + "/earn_clients/wallets/deposit/?asset_id=" + asset_id + "&client_id=" + client_id ).ConfigureAwait(false);
                var list = JsonConvert.DeserializeObject<List<Model.WithdrawalWallet>>(resp);
                return list;
            }
        }

        public async Task<List<Model.WithdrawalWallet>> GetClientWithdrawalAddressAsync(string client_id)
        {
            using (var c = Client)
            {
                var resp = await c.GetStringAsync(prefix + "/earn_clients/wallets/withdrawal/?client_id=" + client_id).ConfigureAwait(false);
                var list = JsonConvert.DeserializeObject<List<Model.WithdrawalWallet>>(resp);
                return list;
            }
        }

        public async Task DepositNotifyAsync(Model.DepositNotifyRequest req)
        {
            using (var c = Client)
            {
                var content = new StringContent(JsonConvert.SerializeObject(req), Encoding.UTF8, "application/json");
                var resp = await c.PostAsync(prefix + "/earn_clients/deposit/notify/", content).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                {
                    var err = JsonConvert.DeserializeObject<Model.ErrorMsg>(await resp.Content.ReadAsStringAsync().ConfigureAwait(false));
                    throw new Exception(err.error_details.FirstOrDefault(x=>!string.IsNullOrEmpty(x.message))?.message);
                }
            }
        }
    }
}
