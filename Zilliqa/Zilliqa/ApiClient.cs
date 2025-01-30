using RestSharp;
using RestSharp.Serializers.NewtonsoftJson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Zilliqa
{
    public class ApiClient
    {
        private RestClient _client;

        public ApiClient(string apiEndpoint)
        {
            _client = new RestClient(apiEndpoint);
            _client.UseSerializer(() => new JsonNetSerializer());
        }

        public Task<GetBlockTransactionsResponse> GetBlockTransactions(ulong blockNum)
        {
            return ExecuteRpcRequest<GetBlockTransactionsResponse>("GetTxnBodiesForTxBlock", $"{blockNum}");
        }

        public Task<GetBlockInfoResponse> GetBlockInfo(ulong blockNum)
        {
            return ExecuteRpcRequest<GetBlockInfoResponse>("GetTxBlock", $"{blockNum}");
        }

        public Task<GetTransactionResponse> GetTransaction(string id)
        {
            return ExecuteRpcRequest<GetTransactionResponse>("GetTransaction", $"{id}");
        }

        public Task<GetBalanceResponse> GetBalance(string address)
        {
            return ExecuteRpcRequest<GetBalanceResponse>("GetBalance", $"{address}");
        }

        public Task<GetMinimumGasPriceResponse> GetMinimumGasPrice()
        {
            return ExecuteRpcRequest<GetMinimumGasPriceResponse>("GetMinimumGasPrice");
        }

        public Task<GetBlockInfoResponse> GetLatestTxBlock()
        {
            return ExecuteRpcRequest<GetBlockInfoResponse>("GetLatestTxBlock");
        }

        public Task<GetSmartContractCodeResponse> GetSmartContractCode(string address)
        {
            return ExecuteRpcRequest<GetSmartContractCodeResponse>("GetSmartContractCode", address);
        }

        private Task<T> ExecuteRpcRequest<T>(string methodName, params object[] bodyParams) where T : new()
        {
            var req = new RestRequest($"", Method.POST, DataFormat.Json);
            var r = new BaseRequest { method = methodName };
            r.@params = bodyParams;
            return ExecuteRequest<T>(req, r);
        }

        public async Task<T> ExecuteRequest<T>(IRestRequest req, object body = null) where T : new()
        {
            if (body != null)
                req.AddJsonBody(body);
            var res = await _client.ExecuteAsync<T>(req).ConfigureAwait(false);
            if (res.IsSuccessful)
                return res.Data;

            //var err = _client.Deserialize<ErrorResponse>(res);
            //if (err.Data?.Message != null)
            //    throw new ApplicationException($"Message: {err.Data.Message}");
            throw new ApplicationException($"Http code: {res.StatusCode}, Error: {res.ErrorMessage}, Content: {res.Content}");
        }
    }
}