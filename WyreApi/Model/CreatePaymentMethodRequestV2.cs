using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public class CreatePaymentMethodRequestV2
    {
        public string plaidProcessorToken { get; set; }
        public string paymentMethodType { get; set; }
        public string country { get; set; }
    }
}
