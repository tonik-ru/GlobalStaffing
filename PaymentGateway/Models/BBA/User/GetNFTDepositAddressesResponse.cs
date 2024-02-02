using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

using GS = GlobalStaffing;

namespace PaymentGateway.Models.BBA.User
{
    public class GetNFTDepositAddressesResponse : BaseResponse
    {
        public GS.GetNFTDepositAddressesResult GetNFTDepositAddressesResult { get; set; }
    }
}