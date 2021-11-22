using System.Collections.Generic;

namespace PaymentGatewayClient.Model
{
    public class InvoiceCoin
    {
        public string CoinCode { get; set; }
        public List<InvoiceCurrency> Currencies{ get; set; }
    }
}
