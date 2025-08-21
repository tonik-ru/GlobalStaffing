using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace emcd.Model
{
    public class GetRewardsResponse : BaseResponse
    {
        public Income[] income { get; set; }
    }

    public class Income
    {
        public int code { get; set; }
        public int timestamp { get; set; }
        public string gmt_time { get; set; }
        public decimal income { get; set; }
        public string type { get; set; }
        public long total_hashrate { get; set; }
    }

}
