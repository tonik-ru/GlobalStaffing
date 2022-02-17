using GS = GlobalStaffing;

namespace PaymentGateway.Models.BBA.User
{
    public class SaveNFTResponse : BaseResponse
    {
        public GS.SaveNFTResult SaveNFTResult { get; set; }
    }
}