using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PaymentGatewayClient.Model
{
    public class CreateChargeResponse : BaseResponse
    {
        public string ChargeId { get; set; }
    }
}