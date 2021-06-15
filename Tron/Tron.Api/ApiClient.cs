using Org.BouncyCastle.Math;
using RestSharp;
using RestSharp.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tron.Api.Model;
using Tron.Net.Common;

namespace Tron.Api
{
    public class ApiClient
    {
        private RestClient client;
        private string apiKey;
        private IRestSerializer serializer;

        public ApiClient(string url, string apiKey)
        {
            client = new RestClient(url);
            serializer = new JsonNetSerializer();
            client.UseSerializer(() => serializer);
            this.apiKey = apiKey;
        }

        public Task<Account> GetAccount(string address)
        {
            var req = new RestRequest($"/wallet/getaccount", Method.POST);
            return ExecuteRequest<Account>(req, new { address, visible = true });
        }

        public Task<Block> GetNowBlock()
        {
            var req = new RestRequest($"/wallet/getnowblock", Method.POST);
            return ExecuteRequest<Block>(req);
        }

        public async Task<long> GetTRC20Balance(string contractAddress, string address)
        {
            var a = AbiUtils.EncodeAddress(address);
            var ca = AddressUtils.ConvertAddressTo42(contractAddress);
            var oa = AddressUtils.ConvertAddressTo42(address);
            var req = new RestRequest($"/wallet/triggerconstantcontract", Method.POST);
            var r = await ExecuteRequest<TriggerConstantContractResult>(req, new { owner_address = oa, contract_address = ca, function_selector = "balanceOf(address)", parameter = a });
            if (!r.result.result)
                return 0;
            var bytes = Utils.FromHexToByteArray(r.constant_result[0]);
            var bi = new BigInteger(bytes);
            return bi.LongValue;
        }

        public async Task<TriggerContractResult> TransferTRC20(string ownerAddress, string contractAddress, string paramStr, int feeLimit)
        {
            //var paramStr = AbiUtils.Encode(new AbiParam("address", toAddress), new AbiParam("uint256", amount));
            var ccr = new CallContractRequest
            {
                contract_address = contractAddress,
                owner_address = ownerAddress,
                function_selector = "transfer(address,uint256)",
                parameter = paramStr,
                fee_limit = feeLimit
            };
            var req = new RestRequest($"/wallet/triggersmartcontract", Method.POST);
            var r = await ExecuteRequest<TriggerContractResult>(req, ccr);
            return r;
        }

        public Task<BroadcastTransactionResult> BroadcastTransaction(string txId, object rawData, string rawDataHex, string[] signature)
        {
            var req = new RestRequest($"/wallet/broadcasttransaction", Method.POST);
            return ExecuteRequest<BroadcastTransactionResult>(req, new { raw_data = rawData, txID = txId, raw_data_hex = rawDataHex, signature });
        }

        public Task<TransactionInfo> GetTransactionInfoById(string txid)
        {
            var req = new RestRequest($"/wallet/gettransactioninfobyid", Method.POST);
            return ExecuteRequest<TransactionInfo>(req, new { value = txid });
        }

        public Task<Transaction> CreateTransaction(string ownerAddress, string toAddress, long amount)
        {
            var tx = new { owner_address = ownerAddress, to_address = toAddress, amount = amount };
            var req = new RestRequest($"/wallet/createtransaction", Method.POST);
            return ExecuteRequest<Transaction>(req, tx);
        }

        public Task<GetTransactionInfoByBlockNumResult> GetTransactionInfoByBlockNum(int blockHeight)
        {
            var tx = new { num = blockHeight };
            var req = new RestRequest($"/wallet/gettransactioninfobyblocknum", Method.POST);
            return ExecuteRequest<GetTransactionInfoByBlockNumResult>(req, tx);
        }

        public Task<BlockInfo> GetBlockByNum(int blockHeight)
        {
            var tx = new { num = blockHeight };
            var req = new RestRequest($"/wallet/getblockbynum", Method.POST);
            return ExecuteRequest<BlockInfo>(req, tx);
        }


        #region Infrastructure
        protected async Task<T> ExecuteRequest<T>(IRestRequest req, object body = null) where T : new()
        {
            if (body != null)
                req.AddJsonBody(body);

            if (!string.IsNullOrEmpty(apiKey))
                req.AddHeader("TRON-PRO-API-KEY", $"{apiKey}");

            req.OnBeforeDeserialization = resp => { resp.ContentType = "application/json"; };

            var res = await client.ExecuteTaskAsync<T>(req);
            if (res.IsSuccessful)
                return res.Data;

            //var err = client.Deserialize<ErrorResponse>(res);
            //if (err.Data != null)
            //    throw new ApplicationException($"Type: {err.Data.Type}, Message: {err.Data.Message}");
            throw new ApplicationException(res.Content);
        }
        #endregion
    }
}