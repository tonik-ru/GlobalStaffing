using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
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

        public event EventHandler<BlockLoadedEventArgs> BlockLoaded;

        public string Address { get { return ownerAddress; } }
        public string PrivateKey { get { return pk.PrivateKeyString; } }

        public Wallet()
        {
            pk = new ECKey();
            ownerAddress = WalletAddress.MainNetWalletAddress(pk).ToString();
        }

        public Wallet(string privateKey, Func<ApiClient> apiClientFactory)
        {
            this.apiClient = apiClientFactory();
            if (!string.IsNullOrEmpty(privateKey))
            {
                pk = ECKey.FromPrivateHexString(privateKey);
                ownerAddress = WalletAddress.MainNetWalletAddress(pk).ToString();
            }
        }

        protected virtual void OnBlockLoaded(ulong blockNum, DateTime blockTimestamp)
        {
            BlockLoaded?.Invoke(this, new BlockLoadedEventArgs { BlockNumber = blockNum, BlockTimestamp = blockTimestamp });
        }

        public async Task<BroadcastTransactionResult> BroadcastTx(PreparedTransaction preparedTx)
        {
            var r2 = await apiClient.BroadcastTransaction(preparedTx.transaction.txID, preparedTx.transaction.raw_data, preparedTx.transaction.raw_data_hex, preparedTx.signatures).ConfigureAwait(false);
            if (r2.code != null)
                throw new ApplicationException($"{r2.code} " + Encoding.Default.GetString(Utils.FromHexToByteArray(r2.message)));
            return r2;
        }

        public async Task<TriggerConstantContractResult> EstimateTRC20Transfer(string contractAddress, string toAddress, long amount)
        {
            var paramStr = AbiUtils.Encode(new AbiParam("address", toAddress), new AbiParam("uint256", amount));

            var r2 = await apiClient.EstimateTRC20Transfer(ownerAddress, contractAddress, paramStr).ConfigureAwait(false);
            return r2;
        }

        public async Task<BroadcastTransactionResult> TransferTRC20(string contractAddress, string toAddress, long amount, ulong fee)
        {
            var ptx = await PrepareTransferTRC20(contractAddress, toAddress, amount, fee).ConfigureAwait(false);
            var r2 = await BroadcastTx(ptx).ConfigureAwait(false);
            return r2;
        }

        public async Task<PreparedTransaction> PrepareTransferTRC20(string contractAddress, string toAddress, long amount, ulong fee)
        {
            var paramStr = AbiUtils.Encode(new AbiParam("address", toAddress), new AbiParam("uint256", amount));
            var r = await apiClient.TransferTRC20(AddressUtils.ConvertAddressTo42(ownerAddress), AddressUtils.ConvertAddressTo42(contractAddress), paramStr, fee).ConfigureAwait(false);
            if (r.transaction?.txID == null)
                throw new ApplicationException("Failed to create transaction");

            var signature = pk.SignHash(r.transaction.txID);
            var res = new PreparedTransaction { transaction = r.transaction, signatures = new string[] { signature } };
            return res;
        }

        public Task<TransactionInfo> GetTransactionInfoById(string txId)
        {
            return apiClient.GetTransactionInfoById(txId);
        }

        public async Task<TxLogInfo> GetTransactionDetails(string txId)
        {
            var r1 = await apiClient.GetTransactionById(txId).ConfigureAwait(false);
            if (r1?.raw_data == null)
                return null;

            var ti = await apiClient.GetTransactionInfoById(txId).ConfigureAwait(false);

            var c = r1.raw_data.contract.First();
            if (c.type == "TransferContract")
            {
                var res = ConvertToTxLogInfo(r1, c, ti.blockNumber, ti.blockTimeStamp);
                if (ti != null)
                {
                    res.ContractResult = ti.contractResult?.FirstOrDefault();
                    res.Fee = ti.fee;
                }
                return res;
            }

            if (ti == null || ti.log?.Any() != true)
                return null;

            var l = ti.log.First();
            if (l.topics[0] != EncodedFunctionNames.Transfer || l.data == null)
                return null;

            var res2 = ConvertToTxLogInfo(ti, l);

            return res2;
        }

        public Task<Transaction2> GetTransactionById(string txId)
        {
            return apiClient.GetTransactionById(txId);
        }

        public Task<long> GetTRC20Balance(string contractAddress, string address)
        {
            return apiClient.GetTRC20Balance(contractAddress, address);
        }

        public async Task<long> GetTRXBalance(string address)
        {
            var r = await apiClient.GetAccount(address).ConfigureAwait(false);
            return r.balance;
        }

        public async Task<long> GetBalance(string contractAddress, string address)
        {
            if (string.IsNullOrEmpty(contractAddress))
                return await GetTRXBalance(address).ConfigureAwait(false);
            return await GetTRC20Balance(contractAddress, address).ConfigureAwait(false);
        }

        public Task<long> GetTRC20ContractDecimals(string contractAddress)
        {
            return apiClient.GetTRC20ContractDecimals(contractAddress);
        }

        public async Task<ulong> GetNowBlock()
        {
            var b = await apiClient.GetNowBlock().ConfigureAwait(false);
            OnBlockLoaded(b.block_header.raw_data.number, b.block_header.raw_data.timestamp);
            return b.block_header.raw_data.number;
            //if ((DateTime.Now - lastBlockGetDate).TotalSeconds < 30)
            //    return latestBlockNum;
            //using (await blockLock.UseWaitAsync())
            //{
            //    if ((DateTime.Now - lastBlockGetDate).TotalSeconds < 30)
            //        return latestBlockNum;
            //    var b = await apiClient.GetNowBlock();
            //    latestBlockNum = b.block_header.raw_data.number;
            //    lastBlockGetDate = DateTime.Now;
            //}

            //return latestBlockNum;
        }

        public async Task<BroadcastTransactionResult> Transfer(string toAddress, long amount)
        {
            var ptx = await PrepareTransfer(toAddress, amount).ConfigureAwait(false);
            var r2 = await BroadcastTx(ptx).ConfigureAwait(false);
            return r2;
        }

        public async Task<PreparedTransaction> PrepareTransfer(string toAddress, long amount)
        {
            var tr = await apiClient.CreateTransaction(AddressUtils.ConvertAddressTo42(ownerAddress), AddressUtils.ConvertAddressTo42(toAddress), amount).ConfigureAwait(false);
            if (tr.txID == null)
                throw new ApplicationException("Failed to create transaction");

            var signature = pk.SignHash(tr.txID);
            //var s2 = await apiClient.SignTransaction(tr, pk.PrivateKeyString).ConfigureAwait(false);
            var res = new PreparedTransaction { transaction = tr, signatures = new string[] { signature } };
            return res;
        }

        public Task<List<TxLogInfo>> GetTRC20Transactions(IEnumerable<string> addresses, IEnumerable<string> contractAddresses, ulong blockNum)
        {
            var decodedAddresses = new HashSet<string>(addresses.DefaultIfEmpty().Select(x => AddressUtils.ConvertAddressTo42(x)));
            var hsContracts = contractAddresses != null ? new HashSet<string>(contractAddresses) : new HashSet<string>();
            return GetTRC20Transactions(decodedAddresses, hsContracts, blockNum);
        }

        public Task<TransactionLogs> GetNativeTransactions(IEnumerable<string> addresses, ulong blockNum)
        {
            var decodedAddresses = new HashSet<string>(addresses.DefaultIfEmpty().Select(x => AddressUtils.ConvertAddressTo42(x)));
            return GetNativeTransactions(decodedAddresses, blockNum);
        }

        public async Task<List<TxLogInfo>> GetTRC20TransactionsByWallet(string addresses, string contractAddress, int limit = 100, bool orderAsc = false)
        {
            var res = new List<TxLogInfo>();
            if (string.IsNullOrWhiteSpace(contractAddress)) return res;
            var txs = await apiClient.GetContractTransactionsByWallet(addresses, contractAddress, limit, orderAsc);
            if (!txs.success)
                throw new Exception($"Error while getting tron transaction: {txs.error}");
            if (txs.data == null)
                return res;
            foreach (var tx in txs.data)
            {
                long.TryParse(tx.value, out var amount);
                res.Add(new TxLogInfo
                {
                    FromAddress = tx.from,
                    ToAddress = tx.to,
                    Amount = amount,
                    ContractAddress = tx.token_info?.address,
                    Timestamp = tx.block_timestamp.ToLocalTime(),
                    TxId = tx.transaction_id,
                });
            }
            return res;
        }

        public async Task<List<TxLogInfo>> GetTRC20Transactions(HashSet<string> decodedAddresses, HashSet<string> contractAddresses, ulong blockNum)
        {
            var res = new List<TxLogInfo>();
            var txs = await apiClient.GetTransactionInfoByBlockNum(blockNum);
            foreach (var tr in txs)
            {
                if (tr.contract_address == null)
                    continue;
                var c1 = WalletAddress.Encode58Check(Utils.FromHexToByteArray(tr.contract_address));
                if (contractAddresses != null && contractAddresses.Any() && !contractAddresses.Contains(c1))
                    continue;
                if (tr.log == null)
                    continue;

                foreach (var l in tr.log)
                {
                    if (l.topics == null || l.topics[0] != EncodedFunctionNames.Transfer || l.data == null || l.topics.Length != 3)
                        continue;
                    var from = WalletAddress.Encode58CheckPrefix(Utils.FromHexToByteArray(l.topics[1]));
                    var to = WalletAddress.Encode58CheckPrefix(Utils.FromHexToByteArray(l.topics[2]));

                    if (decodedAddresses != null && decodedAddresses.Any()
                        && !decodedAddresses.Contains(from)
                        && !decodedAddresses.Contains(to))
                        continue;

                    res.Add(ConvertToTxLogInfo(tr, l));
                }
            }
            return res;
        }

        public async Task<List<TxLogInfo>> GetNativeTransactionsByWallet(string address, int limit = 100, bool orderAsc = false)
        {
            var result = new List<TxLogInfo>();
            GetTransactionsByWalletResponse txs = null;
            var maxRequests = 5;
            do
            {
                txs = txs == null
                    ? await apiClient.GetTransactionsByWallet(address, limit < 100 ? 100 : limit, orderAsc) // since not all transactions are suitable for us, we will request a minimum of 100
                    : await apiClient.GetTransactionsByNextLink(txs.meta.links.next);

                if (!txs.success)
                    throw new Exception($"Error while getting transactions: {txs.error}");

                if (txs.data == null || txs.data.Length == 0)
                    return result;

                foreach (var tx in txs.data)
                {
                    if (tx.raw_data?.contract == null) continue;

                    foreach (var contract in tx.raw_data.contract)
                    {
                        if (contract.type == "TransferContract")
                        {
                            result.Add(ConvertToTxLogInfo(tx, contract, tx.blockNumber, tx.block_timestamp));
                            if (result.Count >= limit)
                                break;
                        }
                    }

                    if (result.Count >= limit)
                        break;
                }
                maxRequests--;
            }
            while (maxRequests > 0 && result.Count < limit && !string.IsNullOrWhiteSpace(txs?.meta?.links?.next));

            return result;
        }


        public async Task<TransactionLogs> GetNativeTransactions(HashSet<string> decodedAddresses, ulong blockNum)
        {
            var res = new TransactionLogs { TxLogs = new List<TxLogInfo>() };

            var bi = await apiClient.GetBlockByNum(blockNum);
            res.BlockDate = bi.block_header.raw_data.timestamp;
            OnBlockLoaded(bi.block_header.raw_data.number, bi.block_header.raw_data.timestamp);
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
                    var from = WalletAddress.Encode58CheckPrefix(Utils.FromHexToByteArray(c.parameter.value.owner_address));
                    var to = WalletAddress.Encode58CheckPrefix(Utils.FromHexToByteArray(c.parameter.value.to_address));

                    if (decodedAddresses != null && decodedAddresses.Any()
                        && !decodedAddresses.Contains(from)
                        && !decodedAddresses.Contains(to))
                        continue;

                    res.TxLogs.Add(ConvertToTxLogInfo(tr, c, blockNum, bi.block_header.raw_data.timestamp));
                }
            }
            return res;
        }

        private TxLogInfo ConvertToTxLogInfo(Transaction2 tr, Contract c, ulong blockNum, DateTime blockDate)
        {
            var res = new TxLogInfo
            {
                Amount = c.parameter.value.amount,
                FromAddress = WalletAddress.Encode58Check(Utils.FromHexToByteArray(c.parameter.value.owner_address)),
                ToAddress = WalletAddress.Encode58Check(Utils.FromHexToByteArray(c.parameter.value.to_address)),
                TxId = tr.txID,
                //Timestamp = tr.raw_data.timestamp,
                BlockNum = blockNum,
                Timestamp = blockDate
            };
            return res;
        }

        private TxLogInfo ConvertToTxLogInfo(TransactionInfo tr, Log l)
        {
            var res = new TxLogInfo
            {
                BlockNum = tr.blockNumber,
                ContractAddress = WalletAddress.Encode58Check(Utils.FromHexToByteArray(tr.contract_address)),
                FromAddress = WalletAddress.Encode58CheckPrefix(Utils.FromHexToByteArray(l.topics[1])),
                ToAddress = WalletAddress.Encode58CheckPrefix(Utils.FromHexToByteArray(l.topics[2])),
                TxId = tr.id,
                Amount = new Org.BouncyCastle.Math.BigInteger(Utils.FromHexToByteArray(l.data)).LongValue,
                Fee = tr.fee,
                Timestamp = tr.blockTimeStamp,
                ContractResult = tr.contractResult?.FirstOrDefault()
            };
            return res;
        }

        public async Task<DateTime> GetBlockTimestampAsync(ulong blockNum)
        {
            var r = await apiClient.GetBlockByNum(blockNum);
            OnBlockLoaded(blockNum, r.block_header.raw_data.timestamp);
            return r.block_header.raw_data.timestamp;
        }

        public async Task<bool> IsContract(string address)
        {
            var r = await apiClient.GetContractInfo(address);
            return address == r?.smart_contract?.contract_address;
        }

        public Task<ChainParams> GetChainParameters()
        {
            return apiClient.GetChainParameters();
        }
    }
}