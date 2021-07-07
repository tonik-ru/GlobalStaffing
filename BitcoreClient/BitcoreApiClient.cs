using BitcoreClient.Model;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitcoreClient
{
    public class BitcoreApiClient
    {
        private RestClient client;
        private string network;
        private string chain = "BTC";

        public BitcoreApiClient(string chain, string apiUrl = "http://144.168.49.242:3000", string network = Network.Mainnet)
        {
            this.network = network.ToLower();
            this.chain = chain;
            client = new RestClient(new Uri(new Uri(apiUrl), "/"));
            client.UseSerializer(() => new JsonNetSerializer());
        }

        public Task<List<Coin>> GetAddressUtxos(string address, int limit = 100000)
        {
            var req = new RestRequest($"/api/{chain}/{network}/address/{address}", Method.GET, DataFormat.Json);
            req.AddQueryParameter("limit", $"{limit}");
            req.AddQueryParameter("unspent", "true");
            return ExecuteRequest<List<Coin>>(req);
        }

        public Task<AddressBalance> GetAddressBalance(string address)
        {
            var req = new RestRequest($"/api/{chain}/{network}/address/{address}/balance", Method.GET, DataFormat.Json);
            return ExecuteRequest<AddressBalance>(req);
        }

        public Task<TrasactionDetails> GetTrasactionDetails(string txid)
        {
            var req = new RestRequest($"/api/{chain}/{network}/tx/{txid}/populated", Method.GET, DataFormat.Json);
            return ExecuteRequest<TrasactionDetails>(req);
        }

        public Task BroadcastRawTransaction(string rawTx)
        {
            var req = new RestRequest($"/api/{chain}/{network}/tx/send", Method.POST, DataFormat.Json);
            return ExecuteRequest<TrasactionDetails>(req, new { rawTx });
        }

        public Task<FeeEstimation> EstimateFee(int blocks = 3)
        {
            var req = new RestRequest($"/api/{chain}/{network}/fee/{blocks}", Method.GET);
            return ExecuteRequest<FeeEstimation>(req);
        }

        public Task<object> BroadcastTransaction(string rawTransaction)
        {
            var req = new RestRequest($"/api/{chain}/{network}/tx/send", Method.POST, DataFormat.Json);
            return ExecuteRequest<object>(req, rawTransaction);
        }

        protected async Task<T> ExecuteRequest<T>(IRestRequest req, object body = null) where T : new()
        {
            if (body != null)
                req.AddJsonBody(body);
            var res = await client.ExecuteAsync<T>(req).ConfigureAwait(false);
            if (res.IsSuccessful)
                return res.Data;

            var err = client.Deserialize<ErrorResponse>(res);
            if (err.Data != null)
                throw new ApplicationException($"Message: {err.Data.message}");
            throw new ApplicationException(res.Content);
        }
    }
}