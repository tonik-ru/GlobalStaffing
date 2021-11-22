using System.Collections.Generic;

namespace PaymentGateway.Models
{
    public class InvoiceCoin
    {
        public string CoinCode { get; set; }
        public List<InvoiceCurrency> Currencies { get; set; }
    }
}