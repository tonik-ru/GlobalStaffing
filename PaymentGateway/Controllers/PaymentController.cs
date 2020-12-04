using PaymentGateway.Controllers.Auth;
using PaymentGateway.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Web.Http;

namespace PaymentGateway.Controllers
{
    //[Authorize]
    [ExceptionHandlerFilter]
    public class PaymentController : ApiController
    {
        private string GetUserName()
        {
            var principal = Request.GetRequestContext().Principal as ClaimsPrincipal;
            if (principal == null)
                return null;
            var name = ClaimsPrincipal.Current.Identity.Name;
            return name;
        }


        [HMACAuthentication]
        public CreateChargeResponse CreateCharge(ChargeRequestDto req)
        {
            if (string.IsNullOrEmpty(req.ClientUuid))
                throw new ApplicationException("Missing ClientUuid");

            var r = new CreateChargeResponse { ChargeId = Guid.NewGuid().ToString(), IsSuccessful = true };
            return r;
        }
    }
}
