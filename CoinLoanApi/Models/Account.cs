using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinLoanApi.Models
{
    public class Account
    {
        public string id { get; set; }
        public DateTime created_at { get; set; }
        public string sub_id { get; set; }
        public decimal interest_rate { get; set; }
        public string currency { get; set; }
        public decimal balance { get; set; }
        public decimal total_accrued { get; set; }
        public decimal pending_accrual { get; set; }
        public decimal daily_accrual { get; set; }
        public DateTime next_payout_date { get; set; }
    }
}
