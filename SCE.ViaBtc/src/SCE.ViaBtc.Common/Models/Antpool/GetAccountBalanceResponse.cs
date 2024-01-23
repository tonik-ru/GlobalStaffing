using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Antpool
{
    public class GetAccountBalanceResponse : BaseResponse<AccountBalanceData>
    {
    }


    public class AccountBalanceData
    {
        public string coin { get; set; }
        public string earningsYesterday { get; set; }
        public string earningsNoPay { get; set; }
        public string earningsTotal { get; set; }
        public long startTime { get; set; }
        public long endTime { get; set; }
        public string effectiveHash { get; set; }
        public string effectiveHashUnit { get; set; }
        public string earningsOfUnit { get; set; }
        public string earningsUnit { get; set; }
        public bool? inComputing { get; set; }
        public string earningsPay { get; set; }
    }

}
