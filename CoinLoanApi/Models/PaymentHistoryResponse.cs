using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinLoanApi.Models
{
    public class PaymentHistoryResponse
    {
        public int count;
        public List<PaymentHistory> records { get; set; }
    }
}
