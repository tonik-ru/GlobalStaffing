using GlobalStaffing;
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
        public PoolWithdrawalAntpool() : base("https://www.antpool.com/")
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
                AntpoolDto antpoolObjResp;
                do
                {
                    antpoolObjResp = await GetWithdrawHistory(page, harvestData.accountName, curCoin, harvestData.userID);
                    if (coinList == null) coinList = antpoolObjResp.data?.auxCoinList;
                    if (antpoolObjResp.data != null)
                        totalResult.AddRange(antpoolObjResp.data.items.Select(x => new PoolWithdrawalItem
                        {
                            ToAddress = x.walletAddress,
                            Amount = decimal.Parse(x.amount),
                            Date = DateTimeOffset.FromUnixTimeMilliseconds(x.creatDate).LocalDateTime,
                            TxId = x.transactionHash,
                            Coin = curCoin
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

            var res = GetSortedAndRanged(totalResult, from, to).ToList();
            return new PoolWithdrawalData { PoolType = harvestData.type, WithdrawalItems = res };
        }

        private async Task<AntpoolDto> GetWithdrawHistory(int page, string accessKey, string coinCode, string userId)
        {
            return await Retry(async () =>
            {
                var url = $"auth/v3/observer/api/pay?accessKey={accessKey}&coinType={coinCode}&observerUserId={userId}&pageNum={page}&pageSize=80";
                var clientResp = await ClientCall(url);
                var viaBtcObjResp = JsonConvert.DeserializeObject<AntpoolDto>(clientResp);
                if (!string.IsNullOrWhiteSpace(viaBtcObjResp.msg))
                    throw new Exception(GenerateRequestErrorMsg(url, clientResp));
                return viaBtcObjResp;
            });
        }
    }
}
