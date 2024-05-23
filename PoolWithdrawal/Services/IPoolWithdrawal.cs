using GlobalStaffing;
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
        PoolWithdrawalData GetPoolWithdrawal(NFTHarvestData harvestData, DateTime? from = null, DateTime? to = null);
    }
}
