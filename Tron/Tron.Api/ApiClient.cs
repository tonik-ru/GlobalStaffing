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

        public Task<BlockInfo> GetNowBlock()
        {
            var req = new RestRequest($"/wallet/getnowblock", Method.POST);
            return ExecuteRequest<BlockInfo>(req);
        }

        public async Task<long> GetTRC20Balance(string contractAddress, string address)
        {
            var a = AbiUtils.EncodeAddress(address);
            var ca = AddressUtils.ConvertAddressTo42(contractAddress);
            var oa = AddressUtils.ConvertAddressTo42(address);
            var req = new RestRequest($"/wallet/triggerconstantcontract", Method.POST);
            var r = await ExecuteRequest<TriggerConstantContractResult>(req, new { owner_address = oa, contract_address = ca, function_selector = "balanceOf(address)", parameter = a }).ConfigureAwait(false);
            //TODO! fix this. investigate, why we may get r.result.result==false for wallet with funds, but on stuck node
            if (!r.result.result)
                throw new ApplicationException("Unknown wallet");
            //return 0;
            var bytes = Utils.FromHexToByteArray(r.constant_result[0]);
            var bi = new BigInteger(bytes);
            return bi.LongValue;
        }

        public async Task<long> GetTRC20ContractDecimals(string contractAddress)
        {
            var ca = AddressUtils.ConvertAddressTo42(contractAddress);
            var oa = AddressUtils.ConvertAddressTo42(contractAddress);
            var req = new RestRequest($"/wallet/triggerconstantcontract", Method.POST);
            var r = await ExecuteRequest<TriggerConstantContractResult>(req, new { owner_address = oa, contract_address = ca, function_selector = "decimals()" }).ConfigureAwait(false);
            if (!r.result.result && r.result.message != null)
                throw new ApplicationException(Encoding.Default.GetString(Utils.FromHexToByteArray(r.result.message)));
            var bytes = Utils.FromHexToByteArray(r.constant_result[0]);
            var bi = new BigInteger(bytes);
            return bi.LongValue;
        }

        public Task<TriggerConstantContractResult> EstimateTRC20Transfer(string ownerAddress, string contractAddress, string paramStr)
        {
            var ca = AddressUtils.ConvertAddressTo42(contractAddress);
            var oa = AddressUtils.ConvertAddressTo42(ownerAddress);

            var ccr = new CallContractRequest
            {
                contract_address = ca,
                owner_address = oa,
                function_selector = "transfer(address,uint256)",
                parameter = paramStr,
            };
            var req = new RestRequest($"/wallet/triggerconstantcontract", Method.POST);
            return ExecuteRequest<TriggerConstantContractResult>(req, ccr);
        }

        public Task<TriggerContractResult> TransferTRC20(string ownerAddress, string contractAddress, string paramStr, ulong feeLimit)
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
            return ExecuteRequest<TriggerContractResult>(req, ccr);
        }

        public Task<BroadcastTransactionResult> BroadcastTransaction(string txId, object rawData, string rawDataHex, string[] signature)
        {
            var req = new RestRequest($"/wallet/broadcasttransaction", Method.POST);
            return ExecuteRequest<BroadcastTransactionResult>(req, new { raw_data = rawData, txID = txId, raw_data_hex = rawDataHex, signature });
        }

        public Task<TransactionInfo> GetTransactionInfoById(string txId)
        {
            var req = new RestRequest($"/wallet/gettransactioninfobyid", Method.POST);
            return ExecuteRequest<TransactionInfo>(req, new { value = txId });
        }

        public Task<Transaction> CreateTransaction(string ownerAddress, string toAddress, long amount)
        {
            var tx = new { owner_address = ownerAddress, to_address = toAddress, amount = amount };
            var req = new RestRequest($"/wallet/createtransaction", Method.POST);
            return ExecuteRequest<Transaction>(req, tx);
        }

        public Task<GetTransactionInfoByBlockNumResult> GetTransactionInfoByBlockNum(ulong blockHeight)
        {
            var tx = new { num = blockHeight };
            var req = new RestRequest($"/wallet/gettransactioninfobyblocknum", Method.POST);
            return ExecuteRequest<GetTransactionInfoByBlockNumResult>(req, tx);
        }

        public Task<BlockInfo> GetBlockByNum(ulong blockHeight)
        {
            var tx = new { num = blockHeight };
            var req = new RestRequest($"/wallet/getblockbynum", Method.POST);
            return ExecuteRequest<BlockInfo>(req, tx);
        }

        public Task<BlockInfo> GetBlockByHash(string hash)
        {
            var tx = new { value = hash };
            var req = new RestRequest($"/wallet/getblockbyid", Method.POST);
            return ExecuteRequest<BlockInfo>(req, tx);
        }

        public Task<GetTransactionsByWalletResponse> GetTransactionsByWallet(string walletAddress, int limit = 100, bool orderAsc = false)
        {
            var req = new RestRequest($"/v1/accounts/{walletAddress}/transactions?limit={limit}&only_confirmed=true&search_internal=false&{GetOrderQuery(orderAsc)}", Method.GET);
            return ExecuteRequest<GetTransactionsByWalletResponse>(req);
        }

        public Task<GetTransactionsByWalletResponse> GetTransactionsByNextLink(string nextUrl)
        {
            Uri uri = new Uri(nextUrl);
            string relativeUri = uri.PathAndQuery;
            var req = new RestRequest(relativeUri, Method.GET);
            return ExecuteRequest<GetTransactionsByWalletResponse>(req);
        }

        public Task<GetContractTransactionsByWalletResponse> GetContractTransactionsByWallet(string walletAddress, string contractAddress, int limit = 100, bool orderAsc = false)
        {
            var req = new RestRequest($"/v1/accounts/{walletAddress}/transactions/trc20?contract_address={contractAddress}&limit={limit}&only_confirmed=true&{GetOrderQuery(orderAsc)}", Method.GET);
            return ExecuteRequest<GetContractTransactionsByWalletResponse>(req);
        }

        private string GetOrderQuery(bool orderAsc)
        {
            return $"order_by={(orderAsc ? "block_timestamp,asc" : "block_timestamp,desc")}";
        }

        public Task<GetContractInfoResponse> GetContractInfo(string address)
        {
            var tx = new { value = address, visible = true };
            var req = new RestRequest($"/wallet/getcontractinfo", Method.POST);
            return ExecuteRequest<GetContractInfoResponse>(req, tx);
        }

        public Task<Transaction2> GetTransactionById(string txId)
        {
            var req = new RestRequest($"/wallet/gettransactionbyid", Method.POST);
            return ExecuteRequest<Transaction2>(req, new { value = txId });
        }

        public Task<ChainParams> GetChainParameters()
        {
            var req = new RestRequest($"/wallet/getchainparameters", Method.POST);
            return ExecuteRequest<ChainParams>(req);
        }

        public Task<object> SignTransaction(object tx, string privateKey)
        {
            var p = new { transaction = tx, privateKey };
            var req = new RestRequest($"/wallet/gettransactionsign", Method.POST);
            return ExecuteRequest<object>(req, p);
        }


        #region Infrastructure
        protected async Task<T> ExecuteRequest<T>(IRestRequest req, object body = null) where T : new()
        {
            if (body != null)
                req.AddJsonBody(body);

            if (!string.IsNullOrEmpty(apiKey))
                req.AddHeader("TRON-PRO-API-KEY", $"{apiKey}");

            req.OnBeforeDeserialization = resp => { resp.ContentType = "application/json"; };

            var res = await client.ExecuteTaskAsync<T>(req).ConfigureAwait(false);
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