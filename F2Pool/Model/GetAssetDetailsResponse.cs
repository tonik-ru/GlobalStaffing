using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool.Model
{
    public class GetAssetDetailsResponse : BaseResponse
    {
        public BalanceInfo balance_info { get; set; }
    }

    public class BalanceInfo
    {
        public decimal balance { get; set; }
        public decimal paid { get; set; }
        public decimal total_income { get; set; }
        public decimal yesterday_income { get; set; }
        public decimal estimated_today_income { get; set; }
    }
}
