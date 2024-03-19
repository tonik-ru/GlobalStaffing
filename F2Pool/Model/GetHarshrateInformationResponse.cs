using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool.Model
{
    public class GetHarshrateInformationResponse : BaseResponse
    {
        public HashRateInfo info { get; set; }
        public string currency { get; set; }
    }

    public class HashRateInfo
    {
        public string name { get; set; }
        public decimal hash_rate { get; set; }
        public decimal h1_hash_rate { get; set; }
        public decimal h24_hash_rate { get; set; }
        public decimal h1_stale_hash_rate { get; set; }
        public decimal h24_stale_hash_rate { get; set; }
        public decimal h24_delay_hash_rate { get; set; }
        public decimal local_hash_rate { get; set; }
        public decimal h24_local_hash_rate { get; set; }
    }

}
