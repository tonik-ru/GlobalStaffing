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
            var api = new ApiClient("https://api.shasta.trongrid.io", "");
            var w = new Wallet(null, () => api);

            try
            {
                var tl = new TransactionLoader(w);
                //get all txs for all addresses and contracts
                tl.StartLoader(null, null, 15610624, 15610824, true, true);
                //filter by addresses
                //tl.StartLoader(new string[] { "TWiy6eD8KLbYSjZnq6QKxEGyxYFU38th2C", "TSNiNbkLRavFiCxLBSq1u81ENqFhY6QZcT" }, null, 15610624, 15610824, true, true);
                //filter by addresses and contract
                //tl.StartLoader(new string[] { "TWiy6eD8KLbYSjZnq6QKxEGyxYFU38th2C", "TSNiNbkLRavFiCxLBSq1u81ENqFhY6QZcT" }, new string[] { "TGvzorUQBGuwRYGhEX4gY3RSxQtQtVFv8g" }, 15610624, 15610824, true, true);
                Tron.Api.Model.GetTransactionsResult r7;
                var lst = new List<Tron.Api.Model.GetTransactionsResult>();
                while ((r7 = await tl.GetNextTransactions()) != null)
                {
                    if (!r7.Transactions.Any())
                        continue;
                    lst.Add(r7);
                }

                var r10 = w.GetNativeTransactions(new string[] { "TWiy6eD8KLbYSjZnq6QKxEGyxYFU38th2C", "TSNiNbkLRavFiCxLBSq1u81ENqFhY6QZcT" }, 15610624).Result;
                var r11 = w.GetTRC20Transactions(new string[] { "TWiy6eD8KLbYSjZnq6QKxEGyxYFU38th2C", "TSNiNbkLRavFiCxLBSq1u81ENqFhY6QZcT" }, null, 15614002).Result;
            }
            catch (Exception e)
            {

            }
        }

        private Wallet GetWallet()
        {
            var api = new ApiClient("https://api.shasta.trongrid.io", "");
            var w = new Wallet("55d7acac995f7fc9693fe22d45bfba6a65c9976051bdc37732343b35cc593bd6", () => api);
            return w;
        }

        public async Task SendTRC20()
        {
            var w = GetWallet();
            var t1 = await w.TransferTRC20("TGvzorUQBGuwRYGhEX4gY3RSxQtQtVFv8g", "TSNiNbkLRavFiCxLBSq1u81ENqFhY6QZcT", 250000, 5000000);
        }

        public async Task SendTRX()
        {
            var w = GetWallet();
            var r9 = await w.Transfer("TSNiNbkLRavFiCxLBSq1u81ENqFhY6QZcT", 320000);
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