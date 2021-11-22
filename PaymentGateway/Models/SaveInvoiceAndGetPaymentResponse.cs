using System.Collections.Generic;

namespace PaymentGateway.Models
{
    public class SaveInvoiceAndGetPaymentResponse : BaseResponse
    {
        public int InvoiceId { get; set; }
        public List<InvoiceCoin> InvoicePayments { get; set; }
    }
}