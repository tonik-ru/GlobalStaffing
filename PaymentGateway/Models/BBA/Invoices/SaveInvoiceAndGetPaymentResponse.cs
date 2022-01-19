using System.Collections.Generic;
using GS = GlobalStaffing;

namespace PaymentGateway.Models.BBA.Invoices
{
    public class SaveInvoiceAndGetPaymentResponse : BaseResponse
    {
        public GS.SaveInvoiceResult SaveInvoiceResult { get; set; }
        public List<GS.InvoiceCoin> InvoicePayments { get; set; }
    }
}