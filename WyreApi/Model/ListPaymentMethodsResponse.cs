using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public class Blockchains
    {
    }

    public class LiquidationBalances
    {
    }

    public class PaymentMethodInfoDTO
    {
        public string id { get; set; }
        public string owner { get; set; }
        [JsonConverter(typeof(EpochTimeConverter))]
        public DateTime createdAt { get; set; }
        public string name { get; set; }
        public string defaultCurrency { get; set; }
        public string status { get; set; }
        public object statusMessage { get; set; }
        public List<object> waitingPrompts { get; set; }
        public string linkType { get; set; }
        public string beneficiaryType { get; set; }
        public bool supportsDeposit { get; set; }
        public object nameOnMethod { get; set; }
        public string last4Digits { get; set; }
        public object brand { get; set; }
        public object expirationDisplay { get; set; }
        public string countryCode { get; set; }
        public object nickname { get; set; }
        public object rejectionMessage { get; set; }
        public bool disabled { get; set; }
        public bool supportsPayment { get; set; }
        public List<string> chargeableCurrencies { get; set; }
        public List<string> depositableCurrencies { get; set; }
        public object chargeFeeSchedule { get; set; }
        public object depositFeeSchedule { get; set; }
        public object minCharge { get; set; }
        public object maxCharge { get; set; }
        public object minDeposit { get; set; }
        public object maxDeposit { get; set; }
        public List<object> documents { get; set; }
        public Blockchains blockchains { get; set; }
        public LiquidationBalances liquidationBalances { get; set; }
        public string srn { get; set; }
    }

    public class ListPaymentMethodsResponse
    {
        public List<PaymentMethodInfoDTO> data { get; set; }
        public int position { get; set; }
        public int recordsTotal { get; set; }
        public int recordsFiltered { get; set; }
    }

}
