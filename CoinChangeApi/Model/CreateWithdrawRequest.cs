using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinChangeApi.Model
{
    public class CreateWithdrawRequest
    {
        public string amount { get; set; }
        public string destination_address { get; set; } 
        public string external_tx_id { get; set; }
        public string asset_id { get; set; }
    }
}
