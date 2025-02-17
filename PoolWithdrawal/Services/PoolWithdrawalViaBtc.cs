using GlobalStaffing;
using GlobalStaffingCrypto;
using Newtonsoft.Json;
using PoolDeposits.Model;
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
        public PoolWithdrawalViaBtc(ILogger logger) : base("https://www.viabtc.net/", logger)
        {
        }

        public async override Task<PoolWithdrawalData> GetPoolWithdrawalAsync(NFTHarvestData harvestData, DateTime? from = null, DateTime? to = null, CoinDatePool coinsDate = null, bool fillWithBlockchain = false)
        {
            var totalResult = new List<PoolWithdrawalItem>();
            var page = 1;
            ViaBtcDto viaBtcObjResp=null;
            do
            {
                var st = ExecutionTimeLogger.Start();
                try
                {
                    viaBtcObjResp = await GetWithdrawHistory(page, harvestData.accessKey).ConfigureAwait(false);
                }
                finally
                {
                    ExecutionTimeLogger.Stop($"PoolWithdrawalViaBtc.GetPoolWithdrawalAsync{(viaBtcObjResp==null?"(interrupted/failed)":"")} p:{page}", st).ConfigureAwait(false).GetAwaiter().GetResult();
                }
                
                
                if (viaBtcObjResp.data.data != null)
                    totalResult.AddRange(viaBtcObjResp.data.data.Select(x => new PoolWithdrawalItem
                    {
                        ToAddress = x.address,
                        Amount = decimal.Parse( x.amount),
                        Date = DateTimeOffset.FromUnixTimeSeconds(x.time).LocalDateTime,
                        TxId = x.tx,
                        Coin = x.coin
                    }).ToList());
                if (from != null && totalResult.LastOrDefault()?.Date < from)
                    break;
                page++;
            } while (viaBtcObjResp.data.has_next);

            return await ComposeResult(harvestData, from, to, coinsDate, totalResult, fillWithBlockchain).ConfigureAwait(false);
        }

        private async Task<ViaBtcDto> GetWithdrawHistory(int page, string accessKey)
        {
            return await Retry(async () =>
            {
                var url = $"res/observer/wallet/withdraw/history?page={page}&limit=100&access_key={accessKey}"; // limit 50 by default but it allowed more for now
                var clientResp = await ClientCall(url).ConfigureAwait(false);
                var viaBtcObjResp = JsonConvert.DeserializeObject<ViaBtcDto>(clientResp);
                if (viaBtcObjResp.message.ToLower() != "ok")
                    throw new Exception(GenerateRequestErrorMsg(url, clientResp));
                return viaBtcObjResp;
            }).ConfigureAwait(false);
        }
    }
}
