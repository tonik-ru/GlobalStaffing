using GS = GlobalStaffing;

namespace PaymentGateway.Models.BBA.Invoices
{
    public class SaveInvoicePaymentRequest
    {
        public GS.SaveSelectedInvoicePaymentInput SaveSelectedInvoicePaymentInput { get; set; }
    }
}