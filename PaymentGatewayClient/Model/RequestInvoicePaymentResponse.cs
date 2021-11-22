using System.Collections.Generic;

namespace PaymentGatewayClient.Model
{
    public class RequestInvoicePaymentResponse : BaseResponse
    {
        public List<InvoiceCoin> InvoicePayments { get; set; }
    }
}
