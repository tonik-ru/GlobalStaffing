using GlobalStaffing;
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
        public static GetPoolWithdrawalResponse GetPoolWithdrawal(IEnumerable<NFTHarvestData> harvestDatas, DateTime? from = null, DateTime? to = null)
        {
            return GetPoolWithdrawalAsync(harvestDatas, from, to).GetAwaiter().GetResult();
        }

        public async static Task<GetPoolWithdrawalResponse> GetPoolWithdrawalAsync(IEnumerable<NFTHarvestData> harvestDatas, DateTime? from = null, DateTime? to = null)
        {
            var result = new List<PoolWithdrawalData>();

            if (harvestDatas != null)
            {
                foreach (var item in harvestDatas)
                {
                    if (item.type == eNFTHarvestDataType.eZil)
                        continue;
                    var pool = PoolWithdrawalFactory.Create(item.type);
                    var poolRes = await pool.GetPoolWithdrawalAsync(item, from, to);
                    result.Add(poolRes);
                    (pool as PoolWithdrawalBase)?.Dispose();
                }
            }

            return new GetPoolWithdrawalResponse { Pools = result };
        }
    }
}
