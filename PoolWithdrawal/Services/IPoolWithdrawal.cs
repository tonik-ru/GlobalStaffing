using GlobalStaffing;
using PoolDeposits.Model;
using PoolWithdrawal.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoolWithdrawal.Services
{
    internal interface IPoolWithdrawal
    {
        Task<PoolWithdrawalData> GetPoolWithdrawalAsync(NFTHarvestData harvestData, DateTime? from = null, DateTime? to = null, CoinDatePool coinsDate = null, bool fillWithBlockchain = false);
    }
}
