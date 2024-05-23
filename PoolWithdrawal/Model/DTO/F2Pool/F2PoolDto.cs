using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoolWithdrawal.Model.DTO.F2Pool
{
    public class F2PoolDto
    {
        public string status { get; set; }
        public Datum[] data { get; set; }
    }

    public class Datum
    {
        public long created_at { get; set; }
        public string address { get; set; }
        public string txid { get; set; }
        public string chain { get; set; }
        public string currency_code { get; set; }
        public string amount { get; set; }
        public float tax { get; set; }
        public string type { get; set; }
    }

}
