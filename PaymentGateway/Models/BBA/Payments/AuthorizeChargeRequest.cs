using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace PaymentGateway.Models.BBA.Payments
{
    public class AuthorizeChargeRequest
    {
        public int ChargeId { get; set; }
        public string Sms { get; set; }
        public string Card2fa { get; set; }
    }
}