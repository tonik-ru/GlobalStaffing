#region using

using PaymentGateway.Controllers.Auth;
using PaymentGateway.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Web.Http;
using Common.Extensions;
using Common.Services;
using PaymentGateway.Biz;
using PaymentGateway.Biz.Services;
using WyreApi.Model;

#endregion

namespace PaymentGateway.Controllers
{
    //[Authorize]
    [ExceptionHandlerFilter]
    public class PaymentController : ApiController
    {
        public static SqlConnection CN => new SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings["db"].ConnectionString);

        private WyreApi.ApiClient GetApiClient()
        {
            var productionStr = System.Configuration.ConfigurationManager.AppSettings["WyreApiProduction"];

            var c = new WyreApi.ApiClient(System.Configuration.ConfigurationManager.AppSettings["WyreApiKey"],
                System.Configuration.ConfigurationManager.AppSettings["WyreApiSecret"],
                productionStr == "1" ? ApiEnvironment.Production : ApiEnvironment.Sandbox);
            return c;
        }

        private string GetUserName()
        {
            var principal = Request.GetRequestContext().Principal as ClaimsPrincipal;
            if (principal == null)
                return null;
            var name = ClaimsPrincipal.Current.Identity.Name;
            return name;
        }

        private string GetUserClaim(string claimType)
        {
            var principal = Request.GetRequestContext().Principal as ClaimsPrincipal;
            var claim = principal?.Claims.First(c => c.Type == claimType);
            return claim?.Value;
        }


        [Route("api/Payment/CreateCharge")]
        [HMACAuthentication]
        [HttpPost]
        public CreateChargeResponse CreateCharge(ChargeRequestDto req)
        {
            if (string.IsNullOrEmpty(req.ClientUuid))
                throw new ApplicationException("Missing ClientUuid");

            var c = GetApiClient();
            var acc = c.GetMasterAccount().GetAwaiter().GetResult();

            var destCurrency = GetUserClaim("Coin");
            var reservationReq = new CreateWalletOrderReservationRequest()
            {
                ReferrerAccountId = acc.Id,
                Amount = req.Amount,
                SourceCurrency = GetUserClaim("FiatCode"),
                DestCurrency = !string.IsNullOrEmpty(destCurrency) ? destCurrency : "USDC",
                Email = req.Email,
                Dest = $"ethereum:{GetUserClaim("Wallet")}",
                FirstName = req.FirstName,
                LastName = req.LastName,
                City = req.City,
                Phone = req.Phone,
                Street1 = req.Street1,
                Country = req.Country,
                PaymentMethod = "debit-card",
                State = req.State,
                PostalCode = req.PostalCode
            };

            var reservationResp = c.CreateWalletOrderReservation(reservationReq).GetAwaiter().GetResult();
            if (string.IsNullOrEmpty(reservationResp.Reservation))
                throw new Exception("Empty Reservation");

            var sqlParams = new List<SqlParameter>();
            sqlParams.Add(new SqlParameter("@id", -1));
            sqlParams.Add(new SqlParameter("@customerID", GetUserClaim(ClaimTypes.NameIdentifier)));
            sqlParams.Add(new SqlParameter("@orderID", reservationResp.Reservation));
            sqlParams.Add(new SqlParameter("@amount", req.Amount));
            sqlParams.Add(new SqlParameter("@email", req.Email));
            sqlParams.Add(new SqlParameter("@firstName", req.FirstName));
            sqlParams.Add(new SqlParameter("@lastName", req.LastName));
            sqlParams.Add(new SqlParameter("@address1", req.Street1));
            sqlParams.Add(new SqlParameter("@city", req.City));
            sqlParams.Add(new SqlParameter("@state", req.State));
            sqlParams.Add(new SqlParameter("@postalCode", req.PostalCode));
            sqlParams.Add(new SqlParameter("@countryCode", req.Country));
            sqlParams.Add(new SqlParameter("@phone", req.Phone));

            if (req.Card != null)
            {
                sqlParams.Add(new SqlParameter("@ccLast4", req.Card.Number.GetLast(4)));
                sqlParams.Add(new SqlParameter("@ccExpDt", new DateTime(Convert.ToInt32(req.Card.Year), Convert.ToInt32(req.Card.Month),1).AddMonths(1).AddDays(-1)));

                var vault = new VaultClient.DataManager(null)
                {
                    AccessKey = ConfigurationManager.AppSettings.Get("VaultKey"),
                    Username = ConfigurationManager.AppSettings.Get("VaultUsername"),
                    Password = ConfigurationManager.AppSettings.Get("VaultPassword")
                };
                var key = vault.AddString($"{req.Card.Number}^{req.Card.Year}^{req.Card.Month}^{req.Card.Cvv}");

                sqlParams.Add(new SqlParameter("@cc", key.EncodedKey));
            }

            var dt = DB.ExecuteDT(CN, "spSaveClientCCOrder", sqlParams.ToArray());

            var r = dt.Rows.Count > 0 ?
                new CreateChargeResponse { ChargeId = dt.Rows[0]["id"].ToString(), IsSuccessful = true } :
                new CreateChargeResponse { ChargeId = "0", IsSuccessful = false };
            return r;
        }

        [Route("api/Payment/SettleCharge")]
        [HMACAuthentication]
        [HttpPost]
        public CreateSettleResponse SettleCharge(SettleRequestDto req)
        {
            if (string.IsNullOrEmpty(req.ChargeId))
                throw new ApplicationException("Missing ChargeId");

            var sqlParams = new List<SqlParameter>();
            sqlParams.Add(new SqlParameter("@id", req.ChargeId));

            var dt = DB.ExecuteDT(CN, "spGetClientCCOrder", sqlParams.ToArray());

            if (dt.Rows.Count > 0)
            {
                ClientCCOrder clientCCOrder = new ClientCCOrder();
                clientCCOrder.PopulateClientCCOrder(dt.Rows[0]);

                if(!string.IsNullOrEmpty(clientCCOrder.TransferID))
                    throw new Exception("Order already settled!");

                var c = GetApiClient();
                var acc = c.GetMasterAccount().GetAwaiter().GetResult();
                var destCurrency = GetUserClaim("Coin");
                var processCardRequest = new ProcessCardRequest
                {
                    DebitCard = new WyreApi.Model.DebitCard
                    {
                        Number = clientCCOrder.Card.Number,
                        Month = clientCCOrder.Card.Month,
                        Year = clientCCOrder.Card.Year,
                        Cvv = clientCCOrder.Card.Cvv
                    },
                    ReservationId = clientCCOrder.OrderID,
                    Amount = clientCCOrder.Amount != null ? Convert.ToDouble(clientCCOrder.Amount) : 0,
                    SourceCurrency = GetUserClaim("FiatCode"),
                    DestCurrency = !string.IsNullOrEmpty(destCurrency) ? destCurrency : "USDC",
                    Dest = $"ethereum:{GetUserClaim("Wallet")}",
                    ReferrerAccountId = acc.Id,
                    GivenName = clientCCOrder.FirstName,
                    FamilyName = clientCCOrder.LastName,
                    Email = clientCCOrder.Email,
                    Phone = clientCCOrder.Phone,
                    Address = new Address
                    {
                        City = clientCCOrder.City,
                        Country = clientCCOrder.CountryCode,
                        PostalCode = clientCCOrder.PostalCode,
                        State = clientCCOrder.State,
                        Street1 = clientCCOrder.Address1
                    }
                };

                var res2 = c.ProcessCard(processCardRequest).GetAwaiter().GetResult();
                var order = c.GetOrderInfo(res2.Id).GetAwaiter().GetResult();

                sqlParams = new List<SqlParameter>();
                sqlParams.Add(new SqlParameter("@id", req.ChargeId));
                sqlParams.Add(new SqlParameter("@customerID", GetUserClaim(ClaimTypes.NameIdentifier)));
                sqlParams.Add(new SqlParameter("@orderID", order.Id));
                sqlParams.Add(new SqlParameter("@transferID", order.TransferId));
                sqlParams.Add(new SqlParameter("@orderStatus", order.Status));

                var dt1 = DB.ExecuteDT(CN, "spSaveClientCCOrder", sqlParams.ToArray());
            }
            else
                throw new Exception($"ChargeID [{req.ChargeId}] not found!");


            var r = new CreateSettleResponse() { SettleResponse = "Settled", IsSuccessful = true };
            return r;
        }

    }
}
