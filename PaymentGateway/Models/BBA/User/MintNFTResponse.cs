using GS = GlobalStaffing;

namespace PaymentGateway.Models.BBA.User
{
    public class MintNFTResponse : BaseResponse
    {
        public GS.MintNFTResult MintNFTResult { get; set; }
    }
}