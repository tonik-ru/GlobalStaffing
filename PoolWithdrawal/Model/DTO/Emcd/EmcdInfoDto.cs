using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoolDeposits.Model.DTO.Emcd
{
    public class EmcdInfoDto : EmcdBaseDto
    {
        public string username { get; set; }
        public IDictionary<string, CoinInfo> coins { get; set; }
    }

    public class CoinInfo
    {
        public decimal balance { get; set; }
        public decimal total_paid { get; set; }
        public string address { get; set; }
        public decimal min_payout { get; set; }
        public decimal total_reward { get; set; }
        public string coin_id { get; set; }
    }
}
