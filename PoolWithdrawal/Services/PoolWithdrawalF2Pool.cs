using GlobalStaffing;
using Newtonsoft.Json;
using PoolWithdrawal.Model;
using PoolWithdrawal.Model.DTO.F2Pool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace PoolWithdrawal.Services
{
    internal class PoolWithdrawalF2Pool : PoolWithdrawalBase
    {
        private static Dictionary<string, List<CoinCurrency>> coinMatch = new Dictionary<string, List<CoinCurrency>>(StringComparer.OrdinalIgnoreCase)
        {
            { "btc",new List<CoinCurrency> { "btc", "htr", "ela", "nmc" } },
            { "ltc",new List<CoinCurrency> { "ltc", "doge" } },
            { "etc",new List<CoinCurrency> { new CoinCurrency("etc-zil", "zil") } },
            { "bch",new List<CoinCurrency> { "bch" } },
            { "ckb",new List<CoinCurrency> { "ckb" } },
            { "rvn",new List<CoinCurrency> { "rvn" } },
            { "zec",new List<CoinCurrency> { "zec" } },
            { "zen",new List<CoinCurrency> { "zen" } },
            { "kda",new List<CoinCurrency> { "kda" } },
            { "hns",new List<CoinCurrency> { "hns" } },
            { "dash",new List<CoinCurrency> { "dash" } },
            { "cfx",new List<CoinCurrency> { "cfx" } },
            { "ethw",new List<CoinCurrency> { "ethw" } },
            { "aleo",new List<CoinCurrency> { new CoinCurrency("aleo-test3", "aleo") } },
            { "kas",new List<CoinCurrency> { "kas" } },
            { "iron",new List<CoinCurrency> { "iron" } },
            { "bel",new List<CoinCurrency> { "bel" } },
            { "space",new List<CoinCurrency> { "space" } },
            { "zeph",new List<CoinCurrency> { "zeph" } },
            { "nexa",new List<CoinCurrency> { "nexa" } },
        };

        private class CoinCurrency
        {
            public string Coin { get; set; }
            public string Currency { get; set; }
            public CoinCurrency(string currency, string coin)
            {
                Coin = coin.ToUpper();
                Currency = currency;
            }
            public CoinCurrency(string currency)
            {
                Coin = currency.ToUpper();
                Currency = currency;
            }
            public static implicit operator CoinCurrency(string currency)
            {
                return new CoinCurrency(currency);
            }
        }

        public PoolWithdrawalF2Pool() : base("https://www.f2pool.com/")
        {
            _webClient.Headers.Add("X-Requested-With", "XMLHttpRequest");
        }

        public override PoolWithdrawalData GetPoolWithdrawal(NFTHarvestData harvestData, DateTime? from = null, DateTime? to = null)
        {
            if (!coinMatch.TryGetValue(harvestData.coinCode, out var coinCurrency))
                throw new Exception($"Not allowed coin code, allowed codes: {string.Join(",", coinMatch.Keys)}");

            var res = new Dictionary<string, List<PoolWithdrawalItem>>();
            foreach (var item in coinCurrency)
            {
                var f2poolObjResp = GetWithdrawHistory(item.Currency, harvestData.accessKey, harvestData.userID);
                if (f2poolObjResp.data == null)
                    continue;
                var totalResult = f2poolObjResp.data.Select(x => new PoolWithdrawalItem
                {
                    Address = x.address,
                    Amount = decimal.Parse(x.amount),
                    Date = DateTimeOffset.FromUnixTimeSeconds(x.created_at).LocalDateTime,
                    TxId = x.txid,
                    Coin = item.Coin
                }).ToList();
                res[item.Coin] = GetSortedAndRanged(totalResult, from, to).ToList();
            }
            return new PoolWithdrawalData { PoolType = harvestData.type, WithdrawalItems = res };
        }

        private F2PoolDto GetWithdrawHistory(string currency,string accessKey, string userId)
        {
            return Retry(() =>
            {
                var url = $"mining-user-{currency}/{accessKey}?user_name={userId}&params=user_name={userId}&currency_code={currency}&account={userId}&action=load_payout_history_outcome";
                var clientResp = ClientCall(url);
                var viaBtcObjResp = JsonConvert.DeserializeObject<F2PoolDto>(clientResp);
                if (viaBtcObjResp.status.ToLower() != "ok")
                    throw new Exception(GenerateRequestErrorMsg(url, clientResp));
                return viaBtcObjResp;
            });
        }
    }
}
