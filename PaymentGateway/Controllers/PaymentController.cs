#region using

using PaymentGateway.Controllers.Auth;
using PaymentGateway.Models;
using System;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Security.Claims;
using System.Web.Http;
using Common.Extensions;
using WyreApi.Model;
using PaymentGateway.Enums;
using PaymentGateway.Helpers;
using PaymentGateway.Models.Neutrino;

#endregion

namespace PaymentGateway.Controllers
{
    //[Authorize]
    [ExceptionHandlerFilter]
    public class PaymentController : ApiController
    {
        private readonly NeutrinoApiClient _neutrinoApiClient = new NeutrinoApiClient(
            ConfigurationManager.AppSettings["NeutrinoUserId"],
            ConfigurationManager.AppSettings["NeutrinoApiKey"]);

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
        public CreateChargeResponse CreateCharge(ChargeRequest req)
        {
            if (!ModelState.IsValid)
                throw new ApplicationException("Model is not valid");

            var binInfo = new BinLookup();
            var merchantCC = new MerchantCC();

            #region Bin

            int.TryParse(GetUserClaim(ClaimTypes.NameIdentifier), out int customerId);
            string ccFirst8 = req.Card.Number.GetFirst(8);
            string ccLast4 = req.Card.Number.GetLast(4);
            if (req.Card != null)
            {
                var merchantDt = DbManager.SpGetMerchantCC(customerId, req.FirstName,
                    req.LastName, req.PostalCode, req.Country, ccFirst8, ccLast4);

                if (merchantDt.Rows.Count > 0)
                {
                    merchantCC.PopulateMerchantCC(merchantDt.Rows[0]);
                    if (merchantCC.ClientId == null)
                    {
                        binInfo = _neutrinoApiClient.BinLookup(ccFirst8);
                        if (!binInfo.Valid)
                            throw new ApplicationException("Credit Card is not valid");
                    }
                }
            }

            #endregion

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
                Dest = $"wallet:{GetUserClaim("Wallet")}",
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

            var vault = new VaultClient.DataManager(null)
            {
                AccessKey = ConfigurationManager.AppSettings.Get("VaultKey"),
                Username = ConfigurationManager.AppSettings.Get("VaultUsername"),
                Password = ConfigurationManager.AppSettings.Get("VaultPassword")
            };

            var ccKey = vault.AddString($"{req.Card.Number}^{req.Card.Year}^{req.Card.Month}^{req.Card.Cvv}");
            var ccExpDate = new DateTime(Convert.ToInt32(req.Card.Year), Convert.ToInt32(req.Card.Month), 1).AddMonths(1).AddDays(-1);

            var dt = DbManager.SpSaveMerchantOrder(-1, customerId, orderId: reservationResp.Reservation, amount: req.Amount,
                email: req.Email, firstName: req.FirstName, lastName: req.LastName, address1: req.Street1, city: req.City, state: req.State,
                postalCode: req.PostalCode, countryCode: req.Country, phone: req.Phone, ccExpDt: ccExpDate, ccBin: ccFirst8,
                ccBrand: binInfo.CardBrand, ccType: binInfo.CardType, ccCategory: binInfo.CardCategory, clientId: merchantCC.ClientId,
                ccCountryCode: binInfo.CountryCode, ccCurrencyCode: binInfo.CurrencyCode, ccIssuer: binInfo.Issuer, ccId: merchantCC.CCId,
                ccIssuerWebsite: binInfo.IssuerWebsite, ccIssuerPhone: binInfo.IssuerPhone, ccLast4: ccLast4, cc: ccKey?.EncodedKey);

            var r = dt.Rows.Count > 0 ?
                new CreateChargeResponse { ChargeId = dt.Rows[0].Field<int>("id"), IsSuccessful = true } :
                new CreateChargeResponse { ChargeId = 0, IsSuccessful = false };
            return r;
        }

        [Route("api/Payment/SettleCharge")]
        [HMACAuthentication]
        [HttpPost]
        public CreateSettleResponse SettleCharge(SettleRequest req)
        {
            if (req.ChargeId < 1)
                throw new ApplicationException("Missing ChargeId");

            var dt = DbManager.SpGetClientCCOrder(req.ChargeId);

            if (dt.Rows.Count > 0)
            {
                #region CC Order

                ClientCCOrder clientCCOrder = new ClientCCOrder();
                clientCCOrder.PopulateClientCCOrder(dt.Rows[0]);

                if (!string.IsNullOrEmpty(clientCCOrder.TransferID))
                    throw new Exception("Order already settled!");

                #endregion

                #region Transaction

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

                var processCardResponse = c.ProcessCard(processCardRequest).GetAwaiter().GetResult();
                if(!string.IsNullOrEmpty(processCardResponse.ErrorMessage?.ToString()))
                    throw new Exception($"Process Card Failed. Message [{processCardResponse.ErrorMessage}]");

                int attempts = 0;
                var order = new OrderInfo();
                while (order.Status != "COMPLETE")
                {
                    order = c.GetOrderInfo(processCardResponse.Id).GetAwaiter().GetResult();
                    if(order.ErrorMessage == "FAILED")
                        throw new Exception($"Settle Failed. Message [{order.ErrorMessage}]");
                }

                int.TryParse(GetUserClaim(ClaimTypes.NameIdentifier), out int customerId);
                var dt1 = DbManager.SpSaveMerchantTransaction(-1, customerId, (int)OrderType.Settlement, req.ChargeId,
                    status: order.Status, transferId: order.TransferId, amount: processCardRequest.Amount);

                var r = new CreateSettleResponse { SettleResponse = "Settled", IsSuccessful = true };
                return r;

                #endregion
            }
            else
                throw new Exception($"ChargeID [{req.ChargeId}] not found!");
        }

        [Route("api/Payment/CreateRefund")]
        [HMACAuthentication]
        [HttpPost]
        public CreateRefundResponse CreateRefund(RefundRequest req)
        {
            if (req.ChargeId < 1)
                throw new ApplicationException("Missing ChargeId");

            throw new NotImplementedException();

            int.TryParse(GetUserClaim(ClaimTypes.NameIdentifier), out int customerId);
            var dt = DbManager.SpSaveMerchantTransaction(-1, customerId, (int)OrderType.Refund, req.ChargeId);
            var r = new CreateRefundResponse() { RefundResponse = "Refunded", IsSuccessful = true };
            return r;
        }

    }
}
