using GS = GlobalStaffing;
using System.Collections.Generic;

namespace PaymentGateway.Models.BBA.User
{
    public class GetNFTLocationsResponse : BaseResponse
    {
        public List<GS.AccountNFTLocation> GetNFTLocations { get; set; }
}
}