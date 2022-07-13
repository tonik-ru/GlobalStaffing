using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinChangeApi.Model
{
    public class CreateClientRequest
    {
        public string client_id { get; set; }
        public string first_name { get; set; }
        public string last_name { get; set; }
        public List<WithdrawalWallet> withdrawal_wallets { get; set; }
    }
}
