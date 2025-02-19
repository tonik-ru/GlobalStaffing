using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoolDeposits.Model.DTO.Antpool
{
    public class YearningsDto
    {
        public string code { get; set; }
        public string msg { get; set; }
        public YearningsData data { get; set; }
    }

    public class YearningsData
    {
        public string coin { get; set; }
        public string earningsYesterday { get; set; }
        public string earningsNoPay { get; set; }
        public string earningsTotal { get; set; }
        public string earningsTotalDoge { get; set; }
        //public float startTime { get; set; }
        //public float endTime { get; set; }
        public string effectiveHash { get; set; }
        public string effectiveHashUnit { get; set; }
        public string earningsOfUnit { get; set; }
        public string earningsUnit { get; set; }
        //public bool inComputing { get; set; }
        public string earningsYesterdayDoge { get; set; }
        public string earningsNoPayDoge { get; set; }
        public Mergecoinrecvlist[] mergeCoinRecvList { get; set; }
    }

    public class Mergecoinrecvlist
    {
        public string coinType { get; set; }
        public string earningsTotal { get; set; }
        public float earningsTotalValue { get; set; }
        public string earningsYesterday { get; set; }
        //public float earningsYesterdayValue { get; set; }
        public string earningsNoPay { get; set; }
        //public float earningsNoPayValue { get; set; }
        public string accumulatedEarningsDate { get; set; }
    }

}
