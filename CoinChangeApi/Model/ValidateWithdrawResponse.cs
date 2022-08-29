using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinChangeApi.Model
{
    public class ValidateWithdrawResponse
    {
        public decimal gross_amount { get; set; }
        public decimal fee_amount { get; set; }
        public decimal net_amount{ get; set; }
        public string withdrawal_status { get; set; }
        public string message { get; set; }
    }
}
