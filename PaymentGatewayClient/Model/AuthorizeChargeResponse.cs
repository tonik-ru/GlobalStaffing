using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PaymentGatewayClient.Model
{
    public class AuthorizeChargeResponse
    {
        public string WalletOrderId { get; set; }
        public bool Success { get; set; }
    }
}
