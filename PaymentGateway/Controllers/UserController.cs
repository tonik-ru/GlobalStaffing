#region using

using System;
using System.Linq;
using System.Net.Http;
using System.Web.Http;
using GS = GlobalStaffing;
using PaymentGateway.Controllers.Auth;
using PaymentGateway.Models.BBA.User;
using System.Security.Claims;
using PaymentGateway.Helpers;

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

        [Route("api/test")]
        [HttpGet]
        public GetCustomersByEmailResponse test()
        {
            try
            {
                var res = GS.restUsers.GetCustomersByEmail("scezakharov@gmail.com");
                return new GetCustomersByEmailResponse { IsSuccessful = true, LookupData = res };
            }
            catch (GS.gsException e)
            {
                return new GetCustomersByEmailResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "GetCustomersByEmail", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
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
                var res = GS.restUsers.CreateNewCustomer(req.Username, req.Password, req.FirstName, req.LastName, req.EmailAddress, req.SecretQuestionsID, req.PhoneCountry, req.PhoneNumber, req.PhoneCarrierName, req.VerificationComplete, GetUserClaim("ThemeUrl"), req.CustomerPrefix);
                return new CreateNewCustomerResponse { IsSuccessful = true, CustomerInfo = res };
            }
            catch (GS.gsException e)
            {
                return new CreateNewCustomerResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "CreateNewCustomer", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }

        [Route("api/User/GetCustomersByEmail")]
        [HMACAuthentication]
        [HttpPost]
        public GetCustomersByEmailResponse GetCustomersByEmail(GetCustomersByEmailRequest req)
        {
            try
            {
                var res = GS.restUsers.GetCustomersByEmail(req.EmailAddress);
                return new GetCustomersByEmailResponse { IsSuccessful = true, LookupData = res };
            }
            catch (GS.gsException e)
            {
                return new GetCustomersByEmailResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "GetCustomersByEmail", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }

        [Route("api/User/CheckUser")]
        [HMACAuthentication]
        [HttpPost]
        public СheckUserResponse CheckUser(СheckUserRequest req)
        {
            try
            {
                var res = GS.restUsers.CheckUser(req.Username, req.PhoneNumber, req.EmailAddress);
                return new СheckUserResponse { IsSuccessful = true, Message = res };
            }
            catch (GS.gsException e)
            {
                return new СheckUserResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "CheckUser", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }

        [Route("api/User/MintNFT")]
        [HMACAuthentication]
        [HttpPost]
        public MintNFTResponse MintNFT(MintNFTRequest req)
        {
            try
            {
                var res = GS.restNFT.MintNFTnoBB(req.MintNFTInput, int.Parse(GetUserClaim(ClaimTypes.NameIdentifier)));
                return new MintNFTResponse { IsSuccessful = true, MintNFTResult = res };
            }
            catch (GS.gsException e)
            {
                return new MintNFTResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "MintNFT", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }

        [Route("api/User/AddNFTCoins")]
        [HMACAuthentication]
        [HttpPost]
        public AddNFTCoinsResponse AddNFTCoins(AddNFTCoinsRequest req)
        {
            try
            {
                var res = GS.restNFT.AddNFTCoins(req.AddNFTCoinsInput);
                return new AddNFTCoinsResponse { IsSuccessful = true, AddNFTCoinsResult = res };
            }
            catch (GS.gsException e)
            {
                return new AddNFTCoinsResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "AddNFTCoins", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }

        [Route("api/User/SaveNFT")]
        [HMACAuthentication]
        [HttpPost]
        public SaveNFTResponse SaveNFT(SaveNFTRequest req)
        {
            try
            {
                var res = GS.restNFT.SaveNFT(req.SaveNFTInput);
                return new SaveNFTResponse { IsSuccessful = true, SaveNFTResult = res };
            }
            catch (GS.gsException e)
            {
                return new SaveNFTResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "SaveNFT", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }

        [Route("api/User/GetNFT")]
        [HMACAuthentication]
        [HttpPost]
        public GetNFTResponse GetNFT(GetNFTRequest req)
        {
            try
            {
                req.GetNFTsInput.includeAssset = true;
                var res = GS.restNFT.GetNFTs(req.GetNFTsInput);
                var extendedRes = new GS.GetNFTsResultExtended(res.nfts);
                return new GetNFTResponse { IsSuccessful = true, GetNFTsResult = extendedRes };
            }
            catch (GS.gsException e)
            {
                return new GetNFTResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "GetNFT", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }

        [Route("api/User/GetNFTDepositAddresses")]
        [HMACAuthentication]
        [HttpPost]
        public GetNFTDepositAddressesResponse GetNFTDepositAddresses(GetNFTDepositAddressesRequest  req)
        {
            try
            {
                var res = GS.restNFT.GetNFTDepositAddresses(req.GetNFTDepositAddressesInput);
                return new GetNFTDepositAddressesResponse  { IsSuccessful = true, GetNFTDepositAddressesResult  = res };
            }
            catch (GS.gsException e)
            {
                return new GetNFTDepositAddressesResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "GetNFTDepositAddresses", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }

        [Route("api/User/GetNFTAssets")]
        [HMACAuthentication]
        [HttpPost]
        public GetNFTAssetsResponse GetNFTAssets(GetNFTAssetsRequest req)
        {
            try
            {
                var res = GS.restNFT.GetNFTAsset(req.GetNFTAssetInput, int.Parse(GetUserClaim(ClaimTypes.NameIdentifier)),true);
                return new GetNFTAssetsResponse { IsSuccessful = true , GetNFTAssetResult = res};
            }
            catch (GS.gsException e)
            {
                return new GetNFTAssetsResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "GetNFTAssets", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }

        [Route("api/User/AddNFTAssets")]
        [HMACAuthentication]
        [HttpPost]
        public AddNFTAssetsResponse AddNFTAssets(AddNFTAssetsRequest req)
        {
            try
            {
                GS.restNFT.AddNFTAssets (Request, req.AddNFTAssetsInput);
                return new AddNFTAssetsResponse { IsSuccessful = true };
            }
            catch (GS.gsException e)
            {
                return new AddNFTAssetsResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "AddNFTAssets", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }

        [Route("api/User/GetNFTLocations")]
        [HMACAuthentication]
        [HttpGet]
        public GetNFTLocationsResponse GetNFTLocations()
        {
            try
            {
                var res = GS.restNFT.GetNFTLocations(int.Parse(GetUserClaim(ClaimTypes.NameIdentifier)));
                return new GetNFTLocationsResponse { IsSuccessful = true, GetNFTLocations = res };
            }
            catch (GS.gsException e)
            {
                return new GetNFTLocationsResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "GetNFTLocations", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }
    }
}