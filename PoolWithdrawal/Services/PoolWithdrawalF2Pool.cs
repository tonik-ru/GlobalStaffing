using GlobalStaffing;
using GlobalStaffingCrypto;
using Newtonsoft.Json;
using PoolDeposits.Model;
using PoolWithdrawal.Model;
using PoolWithdrawal.Model.DTO.F2Pool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PoolWithdrawal.Services
{
    internal class PoolWithdrawalF2Pool : PoolWithdrawalBase
    {
        private static readonly Dictionary<string, List<string>> _coinToCurrencies = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
        {
            { "btc",new List<string> { "btc", "htr", "ela", "nmc" } },
            { "ltc",new List<string> { "ltc", "doge" } },
            { "etc",new List<string> { "etc" } },
            { "zil",new List<string> { "etc-zil" } },
            { "bch",new List<string> { "bch" } },
            { "ckb",new List<string> { "ckb" } },
            { "rvn",new List<string> { "rvn" } },
            { "zec",new List<string> { "zec" } },
            { "zen",new List<string> { "zen" } },
            { "kda",new List<string> { "kda" } },
            { "hns",new List<string> { "hns" } },
            { "dash",new List<string> { "dash" } },
            { "cfx",new List<string> { "cfx" } },
            { "ethw",new List<string> { "ethw" } },
            { "aleo",new List<string> { "aleo-test3" } },
            { "kas",new List<string> { "kas" } },
            { "iron",new List<string> { "iron" } },
            { "bel",new List<string> { "bel" } },
            { "space",new List<string> { "space" } },
            { "zeph",new List<string> { "zeph" } },
            { "nexa",new List<string> { "nexa" } },
        };

        private static readonly Dictionary<string, string> _currencyToCoin = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "zilliqa-etc", "ETC" },
            { "zilliqa-etc-zil", "ZIL" },
        };

        public PoolWithdrawalF2Pool(ILogger logger) : base("https://www.f2pool.com/", logger)
        {
            _httpClient.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        }

        private string CurrencyToCoin(string currency)
        {
            if (_currencyToCoin.TryGetValue(currency, out var code))
                return code;
            return currency.ToUpper();
        }

        public async override Task<PoolWithdrawalData> GetPoolWithdrawalAsync(NFTHarvestData harvestData, PoolFilters filters = null, bool fillWithBlockchain = false)
        {
            if (!_coinToCurrencies.TryGetValue(harvestData.coinCode, out var coinCurrencies))
                throw new Exception($"Not allowed coin code, allowed codes: {string.Join(",", _coinToCurrencies.Keys)}");

            var totalResult = new List<PoolWithdrawalItem>();
            foreach (var item in coinCurrencies)
            {
                var st = ExecutionTimeLogger.Start();
                F2PoolDto f2poolObjResp = null;
                try
                {
                    f2poolObjResp = await GetWithdrawHistory(item, harvestData.accessKey, harvestData.userID).ConfigureAwait(false);
                }
                finally
                {
                    ExecutionTimeLogger.Stop($"PoolWithdrawalF2Pool.GetPoolWithdrawalAsync {item}", st).ConfigureAwait(false).GetAwaiter().GetResult();
                }

                if (f2poolObjResp.data == null)
                    continue;
                totalResult.AddRange(f2poolObjResp.data.Select(x => new PoolWithdrawalItem
                {
                    ToAddress = x.address,
                    Amount = decimal.Parse(x.amount),
                    Date = DateTimeOffset.FromUnixTimeSeconds(x.created_at).LocalDateTime,
                    TxId = x.txid,
                    Coin = CurrencyToCoin(x.currency_code)
                }));
            }

            return await ComposeResult(harvestData, filters, totalResult, fillWithBlockchain);
        }

        protected override Task PoolListManipulate(List<PoolWithdrawalItem> list)
        {
            FixKadenaTxid(list);
            return base.PoolListManipulate(list);
        }

        private void FixKadenaTxid(List<PoolWithdrawalItem> list)
        {
            foreach (var item in list.Where(x => x.Coin.Equals("kda", StringComparison.InvariantCultureIgnoreCase)))
            {
                try
                {
                    byte[] byteData = HexStringToBytes(item.TxId);

                    string base64UrlSafe = Convert.ToBase64String(byteData)
                                            .TrimEnd('=')
                                            .Replace('+', '-')
                                            .Replace('/', '_');
                    item.TxId = base64UrlSafe;
                }
                catch (Exception ex)
                {
                    _logger.Info("PoolWithdrawalF2Pool.FixKadenaTxid", $"Can't decode txid [{item.TxId}] error: {ex}");
                }
            }
        }

        static byte[] HexStringToBytes(string hex)
        {
            int length = hex.Length;
            byte[] bytes = new byte[length / 2];

            for (int i = 0; i < length; i += 2)
            {
                bytes[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
            }

            return bytes;
        }

        //private async Task FixKadenaTxidByUrl(List<PoolWithdrawalItem> list)
        //{
        //    var tasks = list.Where(x => x.Coin.Equals("kda", StringComparison.InvariantCultureIgnoreCase)).Select(async item =>
        //    {
        //        var redirectLnk = await ClientGetRedirection($"kadena-kernel/{item.TxId}").ConfigureAwait(false);
        //        var uri = new Uri(redirectLnk);
        //        if (uri.Segments.Length < 3)
        //            return;
        //        var txid = uri.Segments[uri.Segments.Length - 1];
        //        txid = txid.TrimEnd('=');
        //        if (string.IsNullOrWhiteSpace(txid))
        //            return;
        //        item.TxId = txid;
        //    });
        //    await Task.WhenAll(tasks).ConfigureAwait(false);
        //}

        private async Task<F2PoolDto> GetWithdrawHistory(string currency,string accessKey, string userId)
        {
            return await Retry(async () =>
            {
                var url = $"mining-user-{currency}/{accessKey}?user_name={userId}&params=user_name={userId}&currency_code={currency}&account={userId}&action=load_payout_history_outcome";
                var clientResp = await ClientCall(url).ConfigureAwait(false);
                var viaBtcObjResp = JsonConvert.DeserializeObject<F2PoolDto>(clientResp);
                if (viaBtcObjResp.status.ToLower() != "ok")
                    throw new Exception(GenerateRequestErrorMsg(url, clientResp));
                return viaBtcObjResp;
            }).ConfigureAwait(false);
        }

        private static readonly SemaphoreSlim reqSem = new SemaphoreSlim(1, 1);
        private static DateTime lastCall = DateTime.MinValue;
        private static readonly TimeSpan reqDelay = TimeSpan.FromSeconds(1);
        protected override SemaphoreSlim ReqSem => reqSem;

        protected override DateTime LastCall { get => lastCall; set => lastCall = value; }

        protected override TimeSpan ReqDelay => reqDelay;
    }
}
