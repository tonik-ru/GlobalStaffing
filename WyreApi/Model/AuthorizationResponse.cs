using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public class AuthorizationResponse
    {
        public string WalletOrderId { get; set; }
        public bool SmsNeeded { get; set; }
        public bool Card2faNeeded { get; set; }
        public string Authorization3dsUrl { get; set; }
    }
}
