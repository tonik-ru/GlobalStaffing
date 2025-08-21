using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace emcd.Model
{
    public class GetWorkersDetailsResponse : BaseResponse
    {
        public TotalCount total_count { get; set; }
        public TotalHashrate total_hashrate { get; set; }
        public Detail[] details { get; set; }
    }

    public class TotalCount
    {
        public int all { get; set; }
        public int active { get; set; }
        public int inactive { get; set; }
        public int dead_count { get; set; }
    }

    public class TotalHashrate
    {
        public long hashrate { get; set; }
        public long hashrate1h { get; set; }
        public long hashrate24h { get; set; }
    }

    public class Detail
    {
        public int active { get; set; }
        public long hashrate { get; set; }
        public long hashrate1h { get; set; }
        public long hashrate24h { get; set; }
        public int lastbeat { get; set; }
        public string new_status { get; set; }
        public decimal reject { get; set; }
        public string user { get; set; }
        public string worker { get; set; }
    }

}
