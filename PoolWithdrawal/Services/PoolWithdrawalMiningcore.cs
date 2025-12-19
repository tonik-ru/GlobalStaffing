using GlobalStaffing;
using GlobalStaffingCrypto;
using MiningcoreClient;
using Newtonsoft.Json;
using PoolDeposits.Model;
using PoolWithdrawal.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PoolWithdrawal.Services
{
    internal class PoolWithdrawalMiningcore : PoolWithdrawalBase
    {
        private readonly Client _client;
        public PoolWithdrawalMiningcore(ILogger logger) : base("http://66.216.18.211:3750/", logger)
        {
            _client = new Client();
        }

        public async override Task<PoolWithdrawalData> GetPoolWithdrawalAsync(NFTHarvestData harvestData, PoolFilters filters = null, bool fillWithBlockchain = false)
        {
            var totalResult = new List<PoolWithdrawalItem>();
            var st = ExecutionTimeLogger.Start();

            var pageNum = 0;
            GetPayoutsResponse miningcoreObjResp = null;
            do
            {
                st = ExecutionTimeLogger.Start();
                try
                {
                    miningcoreObjResp = await GetPayoutsHistory(pageNum, harvestData.accessKey).ConfigureAwait(false);
                }
                finally
                {
                    ExecutionTimeLogger.Stop($"PoolWithdrawalMiningcore.GetPayoutsHistory{(miningcoreObjResp == null ? "(interrupted/failed)" : "")} pageNum:{pageNum}", st).ConfigureAwait(false).GetAwaiter().GetResult();
                }

                if (miningcoreObjResp.Data != null)
                    totalResult.AddRange(miningcoreObjResp.Data.Select(x => new PoolWithdrawalItem
                    {
                        ToAddress = x.Address,
                        Amount = x.Amount,
                        Date = DateTimeOffset.FromUnixTimeSeconds(x.CreatedAt).LocalDateTime,
                        TxId = x.TxId,
                        Coin = x.Coin.ToUpper(),
                        MinerShare = x.MinerShare,
                    }).ToList());
                if ((filters?.Pages > 0 && pageNum + 1 >= filters.Pages) // pageNum + 1, because the count starts from 0
                    || (filters?.FromDate != null && totalResult.LastOrDefault()?.Date < filters.FromDate))
                    break;
                pageNum++;
            } while (miningcoreObjResp.HasMore);

            return await ComposeResult(harvestData, filters, totalResult, fillWithBlockchain).ConfigureAwait(false);
        }

        private async Task<GetPayoutsResponse> GetPayoutsHistory(int pageNum, string viewKey)
        {
            return await Retry(async () =>
            {
                return await  _client.WithdrawalsAsync(viewKey, pageNum, 100).ConfigureAwait(false);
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
