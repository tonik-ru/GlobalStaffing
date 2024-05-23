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

        public override PoolWithdrawalData GetPoolWithdrawal(NFTHarvestData harvestData, DateTime? from = null, DateTime? to = null)
        {
            var res = new Dictionary<string, List<PoolWithdrawalItem>>();
            var curCoin = harvestData.coinCode;
            var processedCoins = new HashSet<string>();
            IEnumerable<string> coinList = null;

            do
            {
                var totalResult = new List<PoolWithdrawalItem>();
                var page = 1;
                AntpoolDto antpoolObjResp;
                do
                {
                    antpoolObjResp = GetWithdrawHistory(page, harvestData.accountName, curCoin, harvestData.userID);
                    if (coinList == null) coinList = antpoolObjResp.data?.auxCoinList;
                    if (antpoolObjResp.data != null)
                        totalResult.AddRange(antpoolObjResp.data.items.Select(x => new PoolWithdrawalItem
                        {
                            Address = x.walletAddress,
                            Amount = decimal.Parse(x.amount),
                            Date = DateTimeOffset.FromUnixTimeMilliseconds(x.creatDate).LocalDateTime,
                            TxId = x.transactionHash,
                            Coin = curCoin
                        }).ToList());
                    if (from != null && totalResult.LastOrDefault()?.Date < from)
                        break;
                    page++;
                } while (antpoolObjResp.data.totalPage > antpoolObjResp.data.pageNum);

                res[curCoin] = GetSortedAndRanged(totalResult).ToList();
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

            return new PoolWithdrawalData { PoolType = harvestData.type, WithdrawalItems = res };
        }

        private AntpoolDto GetWithdrawHistory(int page, string accessKey, string coinCode, string userId)
        {
            return Retry(() =>
            {
                var url = $"auth/v3/observer/api/pay?accessKey={accessKey}&coinType={coinCode}&observerUserId={userId}&pageNum={page}&pageSize=80";
                var clientResp = ClientCall(url);
                var viaBtcObjResp = JsonConvert.DeserializeObject<AntpoolDto>(clientResp);
                if (!string.IsNullOrWhiteSpace(viaBtcObjResp.msg))
                    throw new Exception(GenerateRequestErrorMsg(url, clientResp));
                return viaBtcObjResp;
            });
        }
    }
}
