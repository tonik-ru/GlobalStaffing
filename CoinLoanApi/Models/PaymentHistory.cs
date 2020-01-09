using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinLoanApi.Models
{
    public class PaymentHistory
    {
        public string currency { get; set; }
        public decimal amount { get; set; }
        public string type { get; set; }
        public string method { get; set; }
        public string status { get; set; }
        public ulong created_at { get; set; }
        public PaymentDetails details { get; set; }
        public string id { get; set; }
    }
}
