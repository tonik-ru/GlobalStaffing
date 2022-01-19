#region using

using System;
using System.Linq;
using System.Net.Http;
using System.Web.Http;
using GS = GlobalStaffing;
using PaymentGateway.Controllers.Auth;
using PaymentGateway.Models.BBA.User;
using System.Security.Claims;

#endregion

namespace PaymentGateway.Controllers
{
    [ExceptionHandlerFilter]
    public class UserController : ApiController
    {
        private string GetUserClaim(string claimType)
        {
            var principal = Request.GetRequestContext().Principal as ClaimsPrincipal;
            var claim = principal?.Claims.First(c => c.Type == claimType);
            return claim?.Value;
        }

        [Route("api/User/CreateNewCustomer")]
        [HMACAuthentication]
        [HttpPost]
        public CreateNewCustomerResponse CreateNewCustomer(CreateNewCustomerRequest req)
        {
            if (!ModelState.IsValid)
                throw new ApplicationException($"Model is not valid. [{string.Join("; ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage))}]");
            try
            {
                var res = GS.restUsers.CreateNewCustomer(req.Username, req.Password, req.FirstName, req.LastName, req.EmailAddress, req.SecretQuestionsID, req.PhoneCountry, req.PhoneNumber, req.PhoneCarrierName, req.VerificationComplete, GetUserClaim("ThemeUrl"));
                return new CreateNewCustomerResponse { IsSuccessful = true, CustomerInfo = res };
            }
            catch (Exception e)
            {
                System.IO.File.AppendAllText(@"C:\log\PaymentGatewayError.txt",
                    $"{DateTime.Now} - CreateNewCustomer Error\r\n{e}\r\n");
                throw;
            }
        }

        [Route("api/User/GetCustomersByEmail")]
        [HMACAuthentication]
        [HttpPost]
        public GetCustomersByEmailResponse GetCustomersByEmail(GetCustomersByEmailRequest req)
        {
            if (string.IsNullOrEmpty(req.EmailAddress))
                throw new ApplicationException($"Model is not valid. [emailAddress can't be empty]");

            try
            {
                var res = GS.restUsers.GetCustomersByEmail(req.EmailAddress);
                return new GetCustomersByEmailResponse { IsSuccessful = true, LookupData = res };
            }
            catch (Exception e)
            {
                System.IO.File.AppendAllText(@"C:\log\PaymentGatewayError.txt",
                    $"{DateTime.Now} - GetCustomersByEmail Error\r\n{e}\r\n");
                throw;
            }
        }
    }
}