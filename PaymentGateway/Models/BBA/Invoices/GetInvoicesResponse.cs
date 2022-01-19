using GS = GlobalStaffing;

namespace PaymentGateway.Models.BBA.Invoices
{
    public class GetInvoicesResponse : BaseResponse
    {
        public GS.GetInvoicesResult InvocesResult  { get; set; }
    }
}