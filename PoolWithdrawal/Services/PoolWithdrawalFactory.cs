using GlobalStaffing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoolWithdrawal.Services
{
    internal static class PoolWithdrawalFactory
    {
        public static IPoolWithdrawal Create(eNFTHarvestDataType poolType)
        {
            switch (poolType)
            {
                case eNFTHarvestDataType.viaBTC:
                    return new PoolWithdrawalViaBtc();
                case eNFTHarvestDataType.Antpool:
                    return new PoolWithdrawalAntpool();
                case eNFTHarvestDataType.F2Pool:
                    return new PoolWithdrawalF2Pool();
                default:
                    throw new ArgumentException("Unsupported pool type");
            }
        }
    }
}
