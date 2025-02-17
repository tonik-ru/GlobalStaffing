using GlobalStaffing;
using PoolDeposits.Model;
using PoolWithdrawal.Model;
using PoolWithdrawal.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoolWithdrawal
{
    public static class PoolWithdrawalService
    {
        public static GetPoolWithdrawalResponse GetPoolWithdrawal(IEnumerable<NFTHarvestData> harvestDatas, ILogger logger = null, DateTime? from = null, DateTime? to = null)
        {
            return GetPoolWithdrawalAsync(harvestDatas, logger, from, to).GetAwaiter().GetResult();
        }

        public async static Task<GetPoolWithdrawalResponse> GetPoolWithdrawalAsync(IEnumerable<NFTHarvestData> harvestDatas, ILogger logger = null, DateTime? from = null, DateTime? to = null, CoinDates coinsDate = null, bool fillWithBlockchain = false)
        {
            var result = new List<PoolWithdrawalData>();

            if (harvestDatas != null)
            {
                foreach (var item in harvestDatas)
                {
                    if (item.type == eNFTHarvestDataType.eZil)
                        continue;
                    IPoolWithdrawal pool;
                    try
                    {
                        pool = PoolWithdrawalFactory.Create(item.type, logger);
                    }
                    catch (Exception ex)
                    {
                        logger?.Info("PoolWithdrawalService.GetPoolWithdrawalAsync", $"Error getting pool data: {item.poolURL} -  {ex}");
                        continue;
                    }
                    CoinDatePool poolCoinDates = null;
                    coinsDate?.Pools.TryGetValue(item.type, out poolCoinDates);
                    var poolRes = await pool.GetPoolWithdrawalAsync(item, from, to, poolCoinDates);
                    result.Add(poolRes);
                    (pool as PoolWithdrawalBase)?.Dispose();
                }
            }

            return new GetPoolWithdrawalResponse { Pools = result };
        }

        public async static Task FillWithBlockchain(List<PoolWithdrawalItem> items, ILogger logger = null)
        {
            if (items == null || !items.Any())
                return;
            var pool = new PoolWithdrawalViaBtc(logger); // it can be any class derived from PoolWithdrawalBase
            await pool.FillWithBlockchain(items);
        }
    }
}
