using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinChangeApi.Model
{
    public class Transaction
    {
        public string id { get; set; }
        public eTransactionStatus status { get; set; }
        public string client_id { get; set; }
        public string destination_address { get; set; }
        public string note { get; set; }
        public string external_tx_id { get; set; }
        public string asset_id { get; set; }
        public decimal amount { get; set; }
        public DateTime created_at { get; set; }
        public DateTime modified_at { get; set; }
        public string txhash { get; set; }
        public string txhash_url { get; set; }
        public eTransactionType transaction_type { get; set; }
    }
}
