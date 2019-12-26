using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinLoanApi.Models
{
    public class Transaction
    {
        public string id { get; set; }
        public DateTime created_at { get; set; }
        public DateTime cancelled_at { get; set; }
        public DateTime completed_at { get; set; }
        public string interest_account { get; set; }
        public string status { get; set; }
        public string type { get; set; }
        public decimal amount { get; set; }
    }
}
