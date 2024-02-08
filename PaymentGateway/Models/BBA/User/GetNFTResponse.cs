using GS = GlobalStaffing;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace PaymentGateway.Models.BBA.User
{
    public class GetNFTResponse : BaseResponse
    {
        public GS.GetNFTsResultExtended GetNFTsResult { get; set; }
    }
}