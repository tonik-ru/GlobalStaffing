using GlobalStaffing;
using GlobalStaffingCrypto;
using Newtonsoft.Json;
using PoolDeposits.Model;
using PoolDeposits.Model.DTO.Antpool;
using PoolWithdrawal.Model;
using PoolWithdrawal.Model.DTO.Antpool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PoolWithdrawal.Services
{
    internal class PoolWithdrawalAntpool : PoolWithdrawalBase
    {
        public PoolWithdrawalAntpool(ILogger logger) : base("https://www.antpool.com/", logger)
        {
        }

        public async override Task<PoolWithdrawalData> GetPoolWithdrawalAsync(NFTHarvestData harvestData, PoolFilters filters = null, bool fillWithBlockchain = false)
        {
            var curCoin = harvestData.coinCode;
            var totalResult = new List<PoolWithdrawalItem>();
            var withdrawals = await GetPoolWithdrawals(harvestData, curCoin, filters);
            totalResult.AddRange(withdrawals.Items);

            var remainingCoins = withdrawals.Coins?.Where(s => !s.Equals(curCoin, StringComparison.OrdinalIgnoreCase)).ToList();
            if (remainingCoins.Count > 0)
            {
                var tasks = remainingCoins.Select(coin => Task.Run(() => GetPoolWithdrawals(harvestData, coin, filters)));
                var results = await Task.WhenAll(tasks);
                foreach (var item in results)
                {
                    totalResult.AddRange(item.Items);
                }
            }

            return await ComposeResult(harvestData, filters, totalResult, fillWithBlockchain).ConfigureAwait(false);
        }

        private async Task<GetPoolWithdrawalAntpool> GetPoolWithdrawals(NFTHarvestData harvestData, string curCoin, PoolFilters filters = null)
        {
            var totalResult = new List<PoolWithdrawalItem>();
            IEnumerable<string> coinList = null;
            var coinFrom = GetCoinFrom(curCoin, filters);

            var page = 1;
            AntpoolDto antpoolObjResp = null;
            do
            {
                var st = ExecutionTimeLogger.Start();
                try
                {
                    antpoolObjResp = await GetWithdrawHistory(page, harvestData.accountName, curCoin, harvestData.userID, harvestData.coinCode).ConfigureAwait(false);
                }
                finally
                {
                    ExecutionTimeLogger.Stop($"PoolWithdrawalAntpool.GetWithdrawHistory{(antpoolObjResp == null ? "(interrupted/failed)" : "")} {harvestData.accountName}, p:{page} userId:{harvestData.userID} coin:{curCoin}", st).ConfigureAwait(false).GetAwaiter().GetResult();
                }

                if (antpoolObjResp == null)
                    break;
                if (coinList == null) coinList = antpoolObjResp.data?.auxCoinList;
                if (antpoolObjResp.data != null)
                    totalResult.AddRange(antpoolObjResp.data.items.Select(x => new PoolWithdrawalItem
                    {
                        ToAddress = x.walletAddress,
                        Amount = decimal.Parse(x.amount),
                        Date = DateTimeOffset.FromUnixTimeMilliseconds(x.creatDate).LocalDateTime,
                        TxId = x.transactionHash,
                        Coin = curCoin,
                        Status = x.status
                    }).ToList());
                if ((filters?.Pages > 0 && page >= filters.Pages)
                    || (coinFrom != null && totalResult.LastOrDefault()?.Date < coinFrom))
                    break;
                page++;
            } while (antpoolObjResp.data.totalPage > antpoolObjResp.data.pageNum);

            return new GetPoolWithdrawalAntpool { Items = totalResult, Coins = coinList };
        }

        private async Task<AntpoolDto> GetWithdrawHistory(int page, string accessKey, string coinCode, string userId, string mainCoin)
        {
            return await RetryWithTimeout(async (mre) =>
            {
                var mergeCoinType = string.Empty;
                if (string.Equals(coinCode, "DOGE", StringComparison.InvariantCultureIgnoreCase))
                {
                    coinCode = "LTC";
                    mergeCoinType = "DOC";
                }
                else
                    mergeCoinType = coinCode;
                var url = $"auth/v3/observer/api/pay?accessKey={accessKey}&coinType={mainCoin}&observerUserId={userId}&pageNum={page}&pageSize=40";
                //url = $"auth/v3/observer/api/pay?accessKey={accessKey}&coinType={coinCode}&observerUserId={userId}&pageNum={page}&pageSize=80";
                if (!string.IsNullOrWhiteSpace(mergeCoinType) && mergeCoinType != mainCoin)
                    url += $"&mergeCoinType={mergeCoinType}";
                var clientResp = await ClientCall(url, mre).ConfigureAwait(false);
                var viaBtcObjResp = JsonConvert.DeserializeObject<AntpoolDto>(clientResp);
                if (!string.IsNullOrWhiteSpace(viaBtcObjResp.msg))
                    throw new Exception(GenerateRequestErrorMsg(url, clientResp));
                return viaBtcObjResp;
            }, 3, TimeSpan.FromSeconds(10), true).ConfigureAwait(false);
        }

        private async Task<List<string>> GetCoins(string accessKey, string coinCode, string userId)
        {
            return await Retry(async () =>
            {
                var url = $@"https://www.antpool.com/auth/v3/observer/api/earnings/query?accessKey={accessKey}&coinType={coinCode}&observerUserId={userId}";
                var clientResp = await ClientCall(url).ConfigureAwait(false);
                var viaBtcObjResp = JsonConvert.DeserializeObject<YearningsDto>(clientResp);
                if (viaBtcObjResp?.data?.mergeCoinRecvList == null)
                    return new List<string>();
                return viaBtcObjResp.data.mergeCoinRecvList.Select(x => x.coinType).ToList();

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
