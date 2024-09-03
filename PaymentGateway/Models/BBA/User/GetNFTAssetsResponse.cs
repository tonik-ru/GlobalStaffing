using GS = GlobalStaffing;

namespace PaymentGateway.Models.BBA.User
{
    public class GetNFTAssetsResponse : BaseResponse 
    {
        public GS.GetNFTAssetResult GetNFTAssetResult { get; set; }
    }
}