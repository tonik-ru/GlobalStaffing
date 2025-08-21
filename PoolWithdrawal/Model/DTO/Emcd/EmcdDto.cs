using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoolDeposits.Model.DTO.Emcd
{
    public class EmcdDto : EmcdBaseDto
    {
        public PauoutItem[] payouts { get; set; }
        public Result result { get; set; }
    }

    public class Result
    {
        public int limit { get; set; }
        public int offset { get; set; }
        public int total { get; set; }
    }


    public class PauoutItem
    {
        public int timestamp { get; set; }
        public string gmt_time { get; set; }
        public decimal amount { get; set; }
        public string txid { get; set; }
    }


}
