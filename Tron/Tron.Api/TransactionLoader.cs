//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
//using Tron.Api.Model;
//using Tron.Net.Common;

//namespace Tron.Api
//{
//    public class TransactionLoader
//    {
//        private ulong curBlock;
//        private ulong endBlock;
//        private bool includeTrc20;
//        private bool includeTrx;
//        private ApiClient apiClient;
//        private Wallet wallet;
//        private HashSet<string> decodedAddresses;
//        private HashSet<string> contracts;

//        public TransactionLoader(Wallet wallet)
//        {
//            this.wallet = wallet;
//        }

//        public void StartLoader(string[] addresses, string[] contractAddresses, ulong startBlock, ulong endBlock, bool includeTrc20, bool includeTrx)
//        {
//            decodedAddresses = addresses != null ? new HashSet<string>(addresses.Select(x => AddressUtils.ConvertAddressTo42(x))) : new HashSet<string>();
//            contracts = contractAddresses != null ? new HashSet<string>(contractAddresses) : new HashSet<string>();
//            this.includeTrc20 = includeTrc20;
//            this.includeTrx = includeTrx;
//            curBlock = startBlock;
//            this.endBlock = endBlock;
//        }

//        public async Task<BlockTransactions> GetNextTransactions()
//        {
//            if (curBlock > endBlock)
//                return null;
//            var txs = await GetTransactionsInBlock();
//            var res = new BlockTransactions { BlockHeight = curBlock, Transactions = txs };
//            curBlock++;
//            return res;
//        }

//        private async Task<List<TxLogInfo>> GetTransactionsInBlock()
//        {
//            var res = new List<TxLogInfo>();

//            //txs with logs
//            if (includeTrc20)
//            {
//                var txs = await wallet.GetTRC20Transactions(decodedAddresses, contracts, curBlock);
//                res.AddRange(txs);
//            }

//            //only native TRX transactions
//            if (includeTrx)
//            {
//                var txs = await wallet.GetNativeTransactions(decodedAddresses, curBlock);
//                res.AddRange(txs);
//            }
//            return res;
//        }
//    }
//}