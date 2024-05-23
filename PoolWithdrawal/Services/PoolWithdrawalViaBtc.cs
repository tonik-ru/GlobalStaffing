using GlobalStaffing;
using Newtonsoft.Json;
using PoolWithdrawal.Model;
using PoolWithdrawal.Model.DTO.ViaBtc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoolWithdrawal.Services
{
    internal class PoolWithdrawalViaBtc : PoolWithdrawalBase
    {
        public PoolWithdrawalViaBtc() : base("https://www.viabtc.net/")
        {
        }

        public override PoolWithdrawalData GetPoolWithdrawal(NFTHarvestData harvestData, DateTime? from = null, DateTime? to = null)
        {
            var totalResult = new List<PoolWithdrawalItem>();
            var page = 1;
            ViaBtcDto viaBtcObjResp;
            do
            {
                viaBtcObjResp = GetWithdrawHistory(page, harvestData.accessKey);
                if (viaBtcObjResp.data.data != null)
                    totalResult.AddRange(viaBtcObjResp.data.data.Select(x => new PoolWithdrawalItem
                    {
                        Address = x.address,
                        Amount = decimal.Parse( x.amount),
                        Date = DateTimeOffset.FromUnixTimeSeconds(x.time).LocalDateTime,
                        TxId = x.tx,
                        Coin = x.coin
                    }).ToList());
                if (from != null && totalResult.LastOrDefault()?.Date < from)
                    break;
                page++;
            } while (viaBtcObjResp.data.has_next);

            var res = new Dictionary<string, List<PoolWithdrawalItem>>();
            foreach (var item in GetSortedAndRanged(totalResult, from, to))
            {
                if (res.ContainsKey(item.Coin))
                    res[item.Coin].Add(item);
                else
                    res[item.Coin] = new List<PoolWithdrawalItem> { item };
            }
            return new PoolWithdrawalData { PoolType = harvestData.type, WithdrawalItems = res };
        }

        private ViaBtcDto GetWithdrawHistory(int page, string accessKey)
        {
            return Retry(() =>
            {
                var url = $"res/observer/wallet/withdraw/history?page={page}&limit=100&access_key={accessKey}"; // limit 50 by default but it allowed more for now
                var clientResp = ClientCall(url);
                var viaBtcObjResp = JsonConvert.DeserializeObject<ViaBtcDto>(clientResp);
                if (viaBtcObjResp.message.ToLower() != "ok")
                    throw new Exception(GenerateRequestErrorMsg(url, clientResp));
                return viaBtcObjResp;
            });
        }
    }
}
