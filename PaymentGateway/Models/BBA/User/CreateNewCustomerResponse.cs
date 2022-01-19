using GS = GlobalStaffing;

namespace PaymentGateway.Models.BBA.User
{
    public class CreateNewCustomerResponse : BaseResponse
    {
        public GS.siteUsers.NewCustomerInfo CustomerInfo { get; set; }
    }
}