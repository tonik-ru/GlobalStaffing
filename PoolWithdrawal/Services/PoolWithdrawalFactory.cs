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
        public static IPoolWithdrawal Create(eNFTHarvestDataType poolType, ILogger logger)
        {
            switch (poolType)
            {
                case eNFTHarvestDataType.viaBTC:
                    return new PoolWithdrawalViaBtc(logger);
                case eNFTHarvestDataType.Antpool:
                    return new PoolWithdrawalAntpool(logger);
                case eNFTHarvestDataType.F2Pool:
                    return new PoolWithdrawalF2Pool(logger);
                case eNFTHarvestDataType.emcd:
                    return new PoolWithdrawalEmcd(logger);
                case eNFTHarvestDataType.Miningcore:
                    return new PoolWithdrawalMiningcore(logger);
                default:
                    throw new ArgumentException("Unsupported pool type");
            }
        }
    }
}
