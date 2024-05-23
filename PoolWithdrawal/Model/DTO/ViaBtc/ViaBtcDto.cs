using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoolWithdrawal.Model.DTO.ViaBtc
{
    public class ViaBtcDto
    {
        public int code { get; set; }
        public Data data { get; set; }
        public string message { get; set; }
    }

    public class Data
    {
        public int count { get; set; }
        public int curr_page { get; set; }
        public Datum[] data { get; set; }
        public bool has_next { get; set; }
        public int total { get; set; }
        public int total_page { get; set; }
    }

    public class Datum
    {
        public string address { get; set; }
        public string address_url { get; set; }
        public string amount { get; set; }
        public string business { get; set; }
        public string coin { get; set; }
        public int confirmations { get; set; }
        public object external_system { get; set; }
        public int id { get; set; }
        public bool is_inner { get; set; }
        public int need_confirmations { get; set; }
        public string status { get; set; }
        public int time { get; set; }
        public string tx { get; set; }
        public string tx_fee { get; set; }
        public string tx_url { get; set; }
    }

}
