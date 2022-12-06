using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tron.Api;

namespace Tron.Test
{
    public class TestApp
    {
        public async Task LoadTransactions()
        {
            var api = new ApiClient("http://172.20.250.175:8090", "");
            var w = new Wallet(null, () => api);
            var cp = await w.GetChainParameters();

            var r1 = w.GetTRC20Transactions(new HashSet<string>(), new HashSet<string>(), 46414542).Result;

            //try
            //{
            //    var tl = new TransactionLoader(w);
            //    //get all txs for all addresses and contracts
            //    tl.StartLoader(null, null, 15610624, 15610824, true, true);
            //    //filter by addresses
            //    //tl.StartLoader(new string[] { "TWiy6eD8KLbYSjZnq6QKxEGyxYFU38th2C", "TSNiNbkLRavFiCxLBSq1u81ENqFhY6QZcT" }, null, 15610624, 15610824, true, true);
            //    //filter by addresses and contract
            //    //tl.StartLoader(new string[] { "TWiy6eD8KLbYSjZnq6QKxEGyxYFU38th2C", "TSNiNbkLRavFiCxLBSq1u81ENqFhY6QZcT" }, new string[] { "TGvzorUQBGuwRYGhEX4gY3RSxQtQtVFv8g" }, 15610624, 15610824, true, true);
            //    Tron.Api.Model.BlockTransactions r7;
            //    var lst = new List<Tron.Api.Model.BlockTransactions>();
            //    while ((r7 = await tl.GetNextTransactions()) != null)
            //    {
            //        if (!r7.Transactions.Any())
            //            continue;
            //        lst.Add(r7);
            //    }

            //    var r10 = w.GetNativeTransactions(new string[] { "TWiy6eD8KLbYSjZnq6QKxEGyxYFU38th2C", "TSNiNbkLRavFiCxLBSq1u81ENqFhY6QZcT" }, 15610624).Result;
            //    var r11 = w.GetTRC20Transactions(new string[] { "TWiy6eD8KLbYSjZnq6QKxEGyxYFU38th2C", "TSNiNbkLRavFiCxLBSq1u81ENqFhY6QZcT" }, null, 15614002).Result;
            //}
            //catch (Exception e)
            //{

            //}
        }

        private Wallet GetWallet()
        {
            var api = new ApiClient("https://api.shasta.trongrid.io", "");
            var w = new Wallet("eed8084b6bfabb8adbad9d6b1487f6101e54523817e34c9a9d74cdf98a2362d9", () => api);
            return w;
        }

        public async Task SendTRC20()
        {
            var w = GetWallet();
            var t1 = await w.TransferTRC20("TGvzorUQBGuwRYGhEX4gY3RSxQtQtVFv8g", "TSNiNbkLRavFiCxLBSq1u81ENqFhY6QZcT", 250000, 5000000);
        }

        public async Task SendTRX()
        {
            //var pk = Net.Crypto.ECKey.FromPrivateHexString("8e812436a0e3323166e1f0e8ba79e19e217b2c4a53c970d4cca0cfb1078979df");
            //var s1 = pk.SignHash("159817a085f113d099d3d93c051410e9bfe043cc5c20e43aa9a083bf73660145");
            var w = GetWallet();
            var r9 = await w.Transfer("TWiy6eD8KLbYSjZnq6QKxEGyxYFU38th2C", 21000);
            var r10 = await w.GetTransactionById(r9.txid);
            var r11 = await w.GetTransactionInfoById(r9.txid);
            for (int i = 0; i < 60; i++)
            {
                await Task.Delay(100);
                r10 = await w.GetTransactionById(r9.txid);
                r11 = await w.GetTransactionInfoById(r9.txid);
            }
        }

        public async Task Others()
        {
            var w = GetWallet();
            var r3 = await w.GetTRC20Balance("TGvzorUQBGuwRYGhEX4gY3RSxQtQtVFv8g", "TSNiNbkLRavFiCxLBSq1u81ENqFhY6QZcT");
            var r1 = await w.GetTRXBalance("TWiy6eD8KLbYSjZnq6QKxEGyxYFU38th2C");
            var r2 = await w.GetNowBlock();

        }
    }
}