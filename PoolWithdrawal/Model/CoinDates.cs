using GlobalStaffing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoolDeposits.Model
{
    public class CoinDates
    {
        public Dictionary<eNFTHarvestDataType, CoinDatePool> Pools { get; set; } = new Dictionary<eNFTHarvestDataType, CoinDatePool>();
    }

    public class CoinDatePool
    {
        public Dictionary<string, DateTime> Coins { get; set; }
        public DateTime FromDate { get; set; }
    }
}
