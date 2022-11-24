using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PaymentGatewayClient.Model
{
    public class AuthorizeChargeRequest
    {
        public int ChargeId { get; set; }
        public string Sms { get; set; }
        public string Card2fa { get; set; }
    }
}
