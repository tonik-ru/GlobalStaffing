using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace PaymentGateway.Models.BBA.Payments
{
    public class GetChargeStatusRequest
    {
        public int ChargeId { get; set; }
    }
}