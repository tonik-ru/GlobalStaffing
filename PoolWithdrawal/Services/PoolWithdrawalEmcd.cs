using GlobalStaffing;
using GlobalStaffingCrypto;
using Newtonsoft.Json;
using PoolDeposits.Model;
using PoolDeposits.Model.DTO.Emcd;
using PoolWithdrawal.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PoolWithdrawal.Services
{
    internal class PoolWithdrawalEmcd : PoolWithdrawalBase
    {
        public PoolWithdrawalEmcd(ILogger logger) : base("https://api.emcd.io/", logger)
        {
        }

        public async override Task<PoolWithdrawalData> GetPoolWithdrawalAsync(NFTHarvestData harvestData, PoolFilters filters = null, bool fillWithBlockchain = false)
        {
            var totalResult = new List<PoolWithdrawalItem>();
            var st = ExecutionTimeLogger.Start();
            EmcdInfoDto emcdInfoObgResp = null;
            try
            {
                emcdInfoObgResp = await GetInfo(harvestData.apiKey).ConfigureAwait(false);
            }
            finally
            {
                ExecutionTimeLogger.Stop($"PoolWithdrawalEmcd.GetInfo{(emcdInfoObgResp == null ? "(interrupted/failed)" : "")}", st).ConfigureAwait(false).GetAwaiter().GetResult();
            }
            var coins = emcdInfoObgResp?.coins?.Where(x => x.Value.total_paid > 0).Select(x => x.Value.coin_id).ToList();
            if (coins?.Any() == true)
            {
                foreach (var coin in coins)
                {
                    var offset = 0;
                    EmcdDto emcdObjResp = null;
                    do
                    {
                        st = ExecutionTimeLogger.Start();
                        try
                        {
                            emcdObjResp = await GetPayoutsHistory(coin, offset, harvestData.apiKey).ConfigureAwait(false);
                        }
                        finally
                        {
                            ExecutionTimeLogger.Stop($"PoolWithdrawalEmcd.GetPayoutsHistory{(emcdObjResp == null ? "(interrupted/failed)" : "")} offset:{offset}", st).ConfigureAwait(false).GetAwaiter().GetResult();
                        }

                        if (emcdObjResp.payouts != null)
                            totalResult.AddRange(emcdObjResp.payouts.Select(x => new PoolWithdrawalItem
                            {
                                //ToAddress = x.address,
                                Amount = x.amount,
                                Date = DateTimeOffset.FromUnixTimeSeconds(x.timestamp).LocalDateTime,
                                TxId = x.txid,
                                Coin = coin.ToUpper(),
                            }).ToList());
                        if ((filters?.Pages > 0 && offset + emcdObjResp.result.limit >= filters.Pages * emcdObjResp.result.limit)
                            || (filters?.FromDate != null && totalResult.LastOrDefault()?.Date < filters.FromDate))
                            break;
                        offset += emcdObjResp.result.limit;
                    } while (emcdObjResp.result.limit + emcdObjResp.result.offset > emcdObjResp.result.total);
                }
            }

            return await ComposeResult(harvestData, filters, totalResult, fillWithBlockchain).ConfigureAwait(false);
        }

        private async Task<EmcdDto> GetPayoutsHistory(string coin, int offset, string apiKey)
        {
            return await Retry(async () =>
            {
                var url = $"v1/{coin}/payouts/{apiKey}?offset={offset}&limit=20"; // limit 20 by default but it allowed more for now
                var clientResp = await ClientCall(url).ConfigureAwait(false);
                var emcdObjResp = JsonConvert.DeserializeObject<EmcdDto>(clientResp);
                if (!string.IsNullOrEmpty(emcdObjResp.message) && emcdObjResp.message.ToLower() != "success")
                    throw new Exception(GenerateRequestErrorMsg(url, clientResp));
                return emcdObjResp;
            }).ConfigureAwait(false);
        }

        private async Task<EmcdInfoDto> GetInfo(string apiKey)
        {
            return await Retry(async () =>
            {
                var url = $"v2/info/{apiKey}"; // limit 20 by default but it allowed more for now
                var clientResp = await ClientCall(url).ConfigureAwait(false);
                var emcdObjResp = JsonConvert.DeserializeObject<EmcdInfoDto>(clientResp);
                if (!string.IsNullOrEmpty(emcdObjResp.message) && emcdObjResp.message.ToLower() != "success")
                    throw new Exception(GenerateRequestErrorMsg(url, clientResp));
                return emcdObjResp;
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
