using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool
{
    public static class CoinsMapper
    {
        private static readonly Dictionary<string, CoinData> _currencyCoins;
        static CoinsMapper()
        {
            _currencyCoins = new Dictionary<string, CoinData>(StringComparer.OrdinalIgnoreCase)
            {
                { "BTC", new CoinData { Name = "bitcoin", MinPayments = new List<decimal>{ 0.005m, 0.01m, 0.05m, 1, 5 }, AllowedForHashrateModule = true }},
                { "BCH", new CoinData { Name = "bitcoin-cash", AllowedForHashrateModule = true }},
                { "LTC", new CoinData { Name = "litecoin", AllowedForHashrateModule = true }},
                { "CFX", new CoinData { Name = "conflux" } },
                { "DASH", new CoinData { Name = "dash" } },
                { "DCR", new CoinData { Name = "decred" } },
                { "DGB-Q", new CoinData { Name = "digibyte-qubit" } },
                { "DGB-S", new CoinData { Name = "digibyte-scrypt" } },
                { "DGB-SHA", new CoinData { Name = "digibyte-sha256d" } },
                { "DGB-SK", new CoinData { Name = "digibyte-skein" } },
                { "DOGE", new CoinData { Name = "dogecoin" } },
                { "ELC", new CoinData { Name = "elacoin" } },
                { "ETH", new CoinData { Name = "ethereum", MinPayments = new List<decimal>{ 0.2m, 0.5m, 1, 5, 10 } } },
                { "ETC-ONLY", new CoinData { Name = "ethereum-classic", MinPayments = new List<decimal>{ 0.1m, 1, 5, 20, 50 } } }, // we don't use etc as itself, only with zil
                { "HNS", new CoinData { Name = "handshake" } },
                { "HTR", new CoinData { Name = "hathor" } },
                { "KDA", new CoinData { Name = "kadena" } },
                { "CKB", new CoinData { Name = "nervos" } },
                { "NMC", new CoinData { Name = "nmccoin" } },
                { "MEER", new CoinData { Name = "qitmeer-meer" } },
                { "RVN", new CoinData { Name = "raven", MinPayments = new List<decimal>{ 10, 50, 100, 500, 2000 } } },
                { "SC", new CoinData { Name = "siacoin-new" } },
                { "XVG-B2", new CoinData { Name = "verge-blake2s" } },
                { "XVG-G", new CoinData { Name = "verge-groestl" } },
                { "XVG-L", new CoinData { Name = "verge-lyra" } },
                { "XVG-S", new CoinData { Name = "verge-scrypt" } },
                { "XVG-X17", new CoinData { Name = "verge-x17" } },
                { "CHI", new CoinData { Name = "xaya" } },
                { "ZEC", new CoinData { Name = "zcash" } },
                { "ZEN", new CoinData { Name = "zen" } },
                { "ZIL", new CoinData { Name = "zilliqa-etc-zil" } },
                { "ETC", new CoinData { Name = "zilliqa-etc" } },
                { "KAS", new CoinData { Name = "kaspa" } },
                { "LKY", new CoinData { Name = "luckycoin" } },
                { "PEP", new CoinData { Name = "pepecoin" } },
                { "JKC", new CoinData { Name = "junkcoin" } },
            };
        }

        public static decimal GetApproximateMinAmount(string coin, string minimalPaymentAmount)
        {
            var target = decimal.Parse(minimalPaymentAmount);
            _currencyCoins.TryGetValue(coin, out var currency);
            return currency?.MinPayments?.OrderBy(num => Math.Abs(target - num)).First() ?? 0;
        }

        public static string GetCurrency(string coin)
        {
            _currencyCoins.TryGetValue(coin, out var currency);
            return currency?.Name;
        }

        public static string GetHashRateCurrency(string coin)
        {
            _currencyCoins.TryGetValue(coin, out var currency);
            if (currency != null && currency.AllowedForHashrateModule)
                return currency.Name;
            return null;
        }

        public static List<string> GetSupportedCoins()
        {
            return _currencyCoins.Values.Select(currency => currency.Name).ToList();
        }

        public static List<string> GetHashRateSupportedCoins()
        {
            return _currencyCoins.Values.Where(x => x.AllowedForHashrateModule).Select(currency => currency.Name).ToList();
        }

        private class CoinData
        {
            public string Name { get; set; }
            public List<decimal> MinPayments { get; set; }
            public bool AllowedForHashrateModule { get; set; } = false;
        }
    }
}
