using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace emcd.Model
{
    public class GetPayoutsResponse : BaseResponse
    {
        public Payout[] payouts { get; set; }
    }

    public class Payout
    {
        public int timestamp { get; set; }
        public string gmt_time { get; set; }
        public decimal amount { get; set; }
        public string txid { get; set; }
    }

}
