using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace PaymentGateway.Models
{
    public class CreateChargeResponse : BaseResponse
    {
        public string ChargeId { get; set; }
    }
}