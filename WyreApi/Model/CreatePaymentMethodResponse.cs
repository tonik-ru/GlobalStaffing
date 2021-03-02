using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public class CreatePaymentMethodResponse
    {
        public string id { get; set; }
        public string name { get; set; }
        public string status { get; set; }
        public string srn { get; set; }
        public List<string> chargeableCurrencies { get; set; }
        public List<string> depositableCurrencies { get; set; }
        public List<string> chargeFeeSchedule { get; set; }
        public List<string> depositFeeSchedule { get; set; }
    }
}
