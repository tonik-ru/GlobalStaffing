using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinChangeApi.Model
{
    public class WithdrawalWallet
    {
        public string asset_id { get; set; }
        public string address { get; set; }
        public string nickname { get; set; }
    }
}
