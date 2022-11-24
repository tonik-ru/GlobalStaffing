using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace PaymentGateway.Models.BBA.Payments
{
    public class AuthorizeChargeResponse
    {
        public string WalletOrderId { get; set; }
        public bool Success { get; set; }
    }
}