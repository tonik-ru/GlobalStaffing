using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinChangeApi.Model
{
    public class DepositNotifyRequest
    {
        public decimal amount;
        public string asset_id;
        public string client_id;
        public string product;
        public string txhash;
        public DateTime tx_timestamp;
    }
}
