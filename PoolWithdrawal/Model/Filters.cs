using GlobalStaffing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoolDeposits.Model
{
    public class Filters
    {
        public Dictionary<eNFTHarvestDataType, PoolFilters> Pools { get; set; } = new Dictionary<eNFTHarvestDataType, PoolFilters>();
    }

    public class PoolFilters
    {
        public Dictionary<string, DateTime> CoinsFromDate { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int Pages { get; set; } = 1;
    }
}
