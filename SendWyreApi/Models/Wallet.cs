using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SendWyreApi.Models
{
    public class Wallet
    {
        public Dictionary<string, decimal> savingRates { get; set; }
        public string status { get; set; }
        public Dictionary<string, decimal> balances { get; set; }
        public string callbackUrl { get; set; }
        public Dictionary<string, string> depositAddresses { get; set; }
        public Dictionary<string, decimal> totalBalances { get; set; }
        public Dictionary<string, decimal> availableBalances { get; set; }
        public Dictionary<string, decimal> pendingInterestBalances { get; set; }
        public string srn { get; set; }
        public string pusherChannel { get; set; }
        public string notes { get; set; }
        public string name { get; set; }
        public string id { get; set; }
        public string type { get; set; }
    }
}
