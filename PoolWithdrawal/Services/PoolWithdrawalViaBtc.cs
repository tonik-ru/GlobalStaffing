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
using System.Threading;
using System.Threading.Tasks;

namespace PoolWithdrawal.Services
{
    internal class PoolWithdrawalViaBtc : PoolWithdrawalBase
    {
        public PoolWithdrawalViaBtc(ILogger logger) : base("https://www.viabtc.net/", logger)
        {
        }

        public async override Task<PoolWithdrawalData> GetPoolWithdrawalAsync(NFTHarvestData harvestData, PoolFilters filters = null, bool fillWithBlockchain = false)
        {
            var totalResult = new List<PoolWithdrawalItem>();
            var page = 1;
            ViaBtcDto viaBtcObjResp=null;
            do
            {
                var st = ExecutionTimeLogger.Start();
                try
                {
                    viaBtcObjResp = await GetWithdrawHistory(page, harvestData.accessKey, harvestData.userID).ConfigureAwait(false);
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
                if ((filters?.Pages > 0 && page >= filters.Pages)
                    || (filters?.FromDate != null && totalResult.LastOrDefault()?.Date < filters.FromDate))
                    break;
                page++;
            } while (viaBtcObjResp.data.has_next);

            return await ComposeResult(harvestData, filters, totalResult, fillWithBlockchain).ConfigureAwait(false);
        }

        private async Task<ViaBtcDto> GetWithdrawHistory(int page, string accessKey, string userID)
        {
            return await Retry(async () =>
            {
                var url = $"res/observer/wallet/withdraw/history?page={page}&limit=50&access_key={accessKey}&user_id={userID}"; // limit 50 by default but it allowed more for now
                var clientResp = await ClientCall(url).ConfigureAwait(false);
                var viaBtcObjResp = JsonConvert.DeserializeObject<ViaBtcDto>(clientResp);
                if (viaBtcObjResp.message.ToLower() != "ok")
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
