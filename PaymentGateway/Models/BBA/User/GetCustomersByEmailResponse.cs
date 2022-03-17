using System.Collections.Generic;
using GS = GlobalStaffing;

namespace PaymentGateway.Models.BBA.User
{
    public class GetCustomersByEmailResponse : BaseResponse
    {
        public List<GS.LookupItemEx> LookupData { get; set; }
    }
}