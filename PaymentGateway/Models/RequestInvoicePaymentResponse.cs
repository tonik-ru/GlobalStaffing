using System.Collections.Generic;

namespace PaymentGateway.Models
{
    public class RequestInvoicePaymentResponse : BaseResponse
    {
        public List<InvoiceCoin> InvoicePayments { get; set; }
    }
}