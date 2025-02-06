using GlobalStaffing;
using GlobalStaffingCrypto;
using Newtonsoft.Json;
using PoolWithdrawal.Model;
using PoolWithdrawal.Model.DTO.Antpool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoolWithdrawal.Services
{
    internal class PoolWithdrawalAntpool : PoolWithdrawalBase
    {
        public PoolWithdrawalAntpool(ILogger logger) : base("https://www.antpool.com/", logger)
        {
        }

        public async override Task<PoolWithdrawalData> GetPoolWithdrawalAsync(NFTHarvestData harvestData, DateTime? from = null, DateTime? to = null)
        {
            var curCoin = harvestData.coinCode;
            var processedCoins = new HashSet<string>();
            IEnumerable<string> coinList = null;
            var totalResult = new List<PoolWithdrawalItem>();

            do
            {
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
                        ExecutionTimeLogger.Stop($"PoolWithdrawalAntpool.GetWithdrawHistory{(antpoolObjResp==null?"(interrupted/failed)":"")} {harvestData.accountName}, p:{page}", st).ConfigureAwait(false).GetAwaiter().GetResult();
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
                    if (from != null && totalResult.LastOrDefault()?.Date < from)
                        break;
                    page++;
                } while (antpoolObjResp.data.totalPage > antpoolObjResp.data.pageNum);

                processedCoins.Add(curCoin);
                curCoin = null;

                foreach (var item in coinList)
                {
                    if (!processedCoins.Contains(item))
                    {
                        curCoin = item;
                        break;
                    }
                }

            } while (!string.IsNullOrWhiteSpace(curCoin));

            return await ComposeResult(harvestData, from, to, totalResult).ConfigureAwait(false);
        }

        private async Task<AntpoolDto> GetWithdrawHistory(int page, string accessKey, string coinCode, string userId, string mainCoin)
        {
            return await Retry(async () =>
            {
                var mergeCoinType = string.Empty;
                if (string.Equals(coinCode, "DOGE", StringComparison.InvariantCultureIgnoreCase))
                {
                    coinCode = "LTC";
                    mergeCoinType = "DOC";
                }
                else
                    mergeCoinType = coinCode;
                var url = $"auth/v3/observer/api/pay?accessKey={accessKey}&coinType={mainCoin}&observerUserId={userId}&pageNum={page}&pageSize=80";
                //url = $"auth/v3/observer/api/pay?accessKey={accessKey}&coinType={coinCode}&observerUserId={userId}&pageNum={page}&pageSize=80";
                if (!string.IsNullOrWhiteSpace(mergeCoinType) && mergeCoinType != mainCoin)
                    url += $"&mergeCoinType={mergeCoinType}";
                var clientResp = await ClientCall(url).ConfigureAwait(false);
                var viaBtcObjResp = JsonConvert.DeserializeObject<AntpoolDto>(clientResp);
                if (!string.IsNullOrWhiteSpace(viaBtcObjResp.msg))
                    throw new Exception(GenerateRequestErrorMsg(url, clientResp));
                return viaBtcObjResp;
            }).ConfigureAwait(false);
        }
    }
}
