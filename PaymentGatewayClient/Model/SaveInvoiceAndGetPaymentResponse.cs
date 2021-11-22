using System.Collections.Generic;

namespace PaymentGatewayClient.Model
{
    public class SaveInvoiceAndGetPaymentResponse : BaseResponse
    {
        public int InvoiceId { get; set; }
        public List<InvoiceCoin> InvoicePayments { get; set; }
    }
}
