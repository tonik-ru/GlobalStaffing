using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinLoanApi.Models
{
    public class PaymentDetails
    {
        public object confirmations { get; set; }
        public object confirmations_target { get; set; }
        public string hash { get; set; }
        public string block_explorer_link { get; set; }
}
}
