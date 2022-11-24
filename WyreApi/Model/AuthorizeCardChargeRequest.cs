using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public class AuthorizeCardChargeRequest
    {
        public string type { get; set; }
        public string walletOrderId { get; set; }
        public string reservation { get; set; }
        public string sms { get; set; }
        public string card2fa { get; set; }
    }
}
