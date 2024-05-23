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
            var result = new List<PoolWithdrawalData>();

            if (harvestDatas != null)
            {
                foreach (var item in harvestDatas)
                {
                    var pool = PoolWithdrawalFactory.Create(item.type);
                    var poolRes = pool.GetPoolWithdrawal(item, from, to);
                    result.Add(poolRes);
                }
            }

            return new GetPoolWithdrawalResponse { Pools = result };
        }
    }
}
