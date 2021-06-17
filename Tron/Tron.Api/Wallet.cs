using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tron.Api.Model;
using Tron.Net.Common;
using Tron.Net.Crypto;

namespace Tron.Api
{
    public class Wallet
    {
        private ECKey pk;
        //private Func<ApiClient> apiClientFactory;
        private string ownerAddress;
        private ApiClient apiClient;

        public string Address { get { return ownerAddress; } }

        public Wallet(string privateKey, Func<ApiClient> apiClientFactory)
        {
            this.apiClient = apiClientFactory();
            if (!string.IsNullOrEmpty(privateKey))
            {
                pk = ECKey.FromPrivateHexString(privateKey);
                ownerAddress = WalletAddress.MainNetWalletAddress(pk).ToString();
            }
        }

        public async Task<BroadcastTransactionResult> TransferTRC20(string contractAddress, string toAddress, long amount, int fee)
        {
            var paramStr = AbiUtils.Encode(new AbiParam("address", toAddress), new AbiParam("uint256", amount));
            var r = await apiClient.TransferTRC20(AddressUtils.ConvertAddressTo42(ownerAddress), AddressUtils.ConvertAddressTo42(contractAddress), paramStr, fee);
            if (r.transaction?.txID == null)
                throw new ApplicationException("Failed to create transaction");

            var signature = pk.SignHash(r.transaction.txID);
            var r2 = await apiClient.BroadcastTransaction(r.transaction.txID, r.transaction.raw_data, r.transaction.raw_data_hex, new string[] { signature });
            if (r2.message != null)
                throw new ApplicationException(Encoding.Default.GetString(Utils.FromHexToByteArray(r2.message)));
            return r2;
        }

        public Task<TransactionInfo> GetTransactionInfoById(string txid)
        {
            return apiClient.GetTransactionInfoById(txid);
        }

        public Task<long> GetTRC20Balance(string contractAddress, string address)
        {
            return apiClient.GetTRC20Balance(contractAddress, address);
        }

        public async Task<long> GetTRXBalance(string address)
        {
            var r = await apiClient.GetAccount(address);
            return r.balance;
        }

        public Task<Block> GetNowBlock()
        {
            return apiClient.GetNowBlock();
        }

        public async Task<BroadcastTransactionResult> Transfer(string toAddress, long amount)
        {
            var tr = await apiClient.CreateTransaction(AddressUtils.ConvertAddressTo42(ownerAddress), AddressUtils.ConvertAddressTo42(toAddress), amount);
            if (tr.txID == null)
                throw new ApplicationException("Failed to create transaction");

            var signature = pk.SignHash(tr.txID);
            var r2 = await apiClient.BroadcastTransaction(tr.txID, tr.raw_data, tr.raw_data_hex, new string[] { signature });
            return r2;
        }

        public Task<List<TxLogInfo>> GetTRC20Transactions(IEnumerable<string> addresses, IEnumerable<string> contractAddresses, int blockNum)
        {
            var decodedAddresses = new HashSet<string>(addresses.DefaultIfEmpty().Select(x => AddressUtils.ConvertAddressTo42(x)));
            var hsContracts = contractAddresses != null ? new HashSet<string>(contractAddresses) : new HashSet<string>();
            return GetTRC20Transactions(decodedAddresses, hsContracts, blockNum);
        }

        public Task<List<TxLogInfo>> GetNativeTransactions(IEnumerable<string> addresses, int blockNum)
        {
            var decodedAddresses = new HashSet<string>(addresses.DefaultIfEmpty().Select(x => AddressUtils.ConvertAddressTo42(x)));
            return GetNativeTransactions(decodedAddresses, blockNum);
        }

        public async Task<List<TxLogInfo>> GetTRC20Transactions(HashSet<string> decodedAddresses, HashSet<string> contractAddresses, int blockNum)
        {
            var res = new List<TxLogInfo>();
            var txs = await apiClient.GetTransactionInfoByBlockNum(blockNum);
            foreach (var tr in txs)
            {
                if (tr.contract_address == null)
                    continue;
                var c1 = WalletAddress.Encode58Check(Utils.FromHexToByteArray(tr.contract_address));
                if (!contractAddresses.Contains(c1) && contractAddresses.Any())
                    continue;
                if (tr.log == null)
                    continue;
                
                foreach (var l in tr.log)
                {
                    if (l.topics[0] != EncodedFunctionNames.Transfer || l.data == null)
                        continue;
                    var from = WalletAddress.Encode58CheckPrefix(Utils.FromHexToByteArray(l.topics[1]));
                    var to = WalletAddress.Encode58CheckPrefix(Utils.FromHexToByteArray(l.topics[2]));

                    if (!decodedAddresses.Contains(from) && !decodedAddresses.Contains(to) && decodedAddresses.Any())
                        continue;

                    res.Add(new TxLogInfo
                    {
                        BlockNum = tr.blockNumber,
                        ContractAddress = c1,
                        FromAddress = from,
                        ToAddress = to,
                        TxId = tr.id,
                        Amount = new Org.BouncyCastle.Math.BigInteger(Utils.FromHexToByteArray(l.data)).LongValue
                    });
                }
            }
            return res;
        }

        public async Task<List<TxLogInfo>> GetNativeTransactions(HashSet<string> decodedAddresses, int blockNum)
        {
            var res = new List<TxLogInfo>();

            var bi = await apiClient.GetBlockByNum(blockNum);
            if (bi.transactions == null)
                return res;
            foreach (var tr in bi.transactions)
            {
                if (tr.ret?.Any(x => x.contractRet == "SUCCESS") != true)
                    continue;

                foreach (var c in tr.raw_data.contract)
                {
                    if (c.type != "TransferContract")
                        continue;
                    if (!decodedAddresses.Contains(c.parameter.value.owner_address)
                        && !decodedAddresses.Contains(c.parameter.value.to_address)
                        && decodedAddresses.Any())
                        continue;
                    res.Add(new TxLogInfo
                    {
                        TxId = tr.txID,
                        BlockNum = bi.block_header.raw_data.number,
                        FromAddress = WalletAddress.Encode58Check(Utils.FromHexToByteArray(c.parameter.value.owner_address)),
                        ToAddress = WalletAddress.Encode58Check(Utils.FromHexToByteArray(c.parameter.value.to_address)),
                        Amount = c.parameter.value.amount
                    });
                }
            }
            return res;
        }
    }
}