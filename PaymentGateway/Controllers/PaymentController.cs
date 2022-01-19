#region using

using PaymentGateway.Controllers.Auth;
using PaymentGateway.Models.BBA.Payments;
using System;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Security.Claims;
using System.Threading;
using System.Web.Http;
using Common.Extensions;
using WyreApi.Model;
using PaymentGateway.Enums;
using PaymentGateway.Helpers;
using PaymentGateway.Models.Neutrino;
using System.Collections.Generic;
using GSCrypto = GlobalStaffingCrypto;
using GS = GlobalStaffing;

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
            var productionStr = ConfigurationManager.AppSettings["WyreApiProduction"];

            var c = new WyreApi.ApiClient(ConfigurationManager.AppSettings["WyreApiKey"],
                ConfigurationManager.AppSettings["WyreApiSecret"],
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
                throw new ApplicationException($"Model is not valid. [{string.Join("; ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage))}]");

            try
            {
                var binInfo = new BinLookup();
                var merchantCC = new MerchantCC();

                #region Bin

                int.TryParse(GetUserClaim(ClaimTypes.NameIdentifier), out int customerId);
                string ccFirst8 = req.Card.Number.GetFirst(8);
                string ccLast4 = req.Card.Number.GetLast(4);
                if (req.Card != null)
                {
                    var merchantDt = DbManager.GetMerchantCC(customerId, req.FirstName,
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
                    Dest = $"wallet:{GetUserClaim("WyreAccount")}", // sub account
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
                    throw new ApplicationException("Empty Reservation");

                VaultClient.IStorageKey ccKey = null;
                if (merchantCC.CCId == null)
                {
                    var vault = new VaultClient.DataManager(null)
                    {
                        AccessKey = ConfigurationManager.AppSettings.Get("VaultKey"),
                        Username = ConfigurationManager.AppSettings.Get("VaultUsername"),
                        Password = ConfigurationManager.AppSettings.Get("VaultPassword")
                    };
                    ccKey = vault.AddString($"{req.Card.Number}^{req.Card.Year}^{req.Card.Month}^{req.Card.Cvv}");
                }

                var ccExpDate = new DateTime(Convert.ToInt32(req.Card.Year), Convert.ToInt32(req.Card.Month), 1).AddMonths(1).AddDays(-1);

                var dt = DbManager.SaveMerchantOrder(-1, customerId, orderId: reservationResp.Reservation, amount: req.Amount,
                    email: req.Email, firstName: req.FirstName, lastName: req.LastName, address1: req.Street1, city: req.City, state: req.State,
                    postalCode: req.PostalCode, countryCode: req.Country, phone: req.Phone, ccExpDt: ccExpDate, ccBin: ccFirst8,
                    ccBrand: binInfo.CardBrand, ccType: binInfo.CardType, ccCategory: binInfo.CardCategory, clientId: merchantCC.ClientId,
                    ccCountryCode: binInfo.CountryCode, ccCurrencyCode: binInfo.CurrencyCode, ccIssuer: binInfo.Issuer, ccId: merchantCC.CCId,
                    ccIssuerWebsite: binInfo.IssuerWebsite, ccIssuerPhone: binInfo.IssuerPhone, ccLast4: ccLast4, cc: ccKey?.EncodedKey);

                var r = dt.Rows.Count > 0 ?
                    new CreateChargeResponse
                    {
                        ChargeId = dt.Rows[0].Field<int>("id"),
                        ClientId = $"{dt.Rows[0].Field<int>("clientID")}.{dt.Rows[0].Field<int>("ccID")}",
                        IsSuccessful = true
                    } :
                    new CreateChargeResponse { ChargeId = 0, IsSuccessful = false };
                return r;
            }
            catch (ApplicationException)
            {
                throw;
            }
            catch (Exception e)
            {
                System.IO.File.AppendAllText(@"C:\log\PaymentGatewayError.txt",
                    $"{DateTime.Now} - CreateCharge Error\r\n{e}\r\n");
                throw;
            }
        }

        [Route("api/Payment/SettleCharge")]
        [HMACAuthentication]
        [HttpPost]
        public CreateSettleResponse SettleCharge(SettleRequest req)
        {
            if (req.ChargeId < 1)
                throw new ApplicationException("Missing ChargeId");

            try
            {
                var dt = DbManager.GetClientCCOrder(req.ChargeId);

                if (dt.Rows.Count > 0)
                {
                    #region CC Order

                    ClientCCOrder clientCCOrder = new ClientCCOrder();
                    clientCCOrder.PopulateClientCCOrder(dt.Rows[0]);

                    if (!string.IsNullOrEmpty(clientCCOrder.TransferID))
                        throw new ApplicationException("Order already settled!");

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
                        Dest = $"ethereum:{GetUserClaim("WyreAccount")}",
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

                    int.TryParse(GetUserClaim(ClaimTypes.NameIdentifier), out int customerId);

                    DbManager.SaveMerchantOrder(req.ChargeId, customerId, confirmStatus: (int)OrderStatus.ReadyToSubmit);
                    var processCardResponse = c.ProcessCard(processCardRequest).GetAwaiter().GetResult();
                    DbManager.SaveMerchantOrder(req.ChargeId, customerId, confirmStatus: (int)OrderStatus.Submitted);
                    if (!string.IsNullOrEmpty(processCardResponse.ErrorMessage?.ToString()))
                        throw new ApplicationException($"Process Card Failed. Message [{processCardResponse.ErrorMessage}]");

                    DbManager.SaveMerchantOrder(req.ChargeId, customerId, confirmStatus: (int)OrderStatus.Confirmed);
                    bool orderAccepted = false;
                    var order = c.GetOrderInfo(processCardResponse.Id).GetAwaiter().GetResult();
                    while (!orderAccepted)
                    {
                        switch (order.Status)
                        {
                            case "PROCESSING":
                            case "COMPLETE":
                                orderAccepted = true;
                                break;
                            case "RUNNING_CHECKS":
                                Thread.Sleep(3 * 1000);
                                order = c.GetOrderInfo(processCardResponse.Id).GetAwaiter().GetResult();
                                break;
                            case "FAILED":
                                DbManager.SaveMerchantOrder(req.ChargeId, customerId, confirmStatus: (int)OrderStatus.Failed, confirmReason: order.ErrorMessage);
                                throw new Exception($"Settle Failed. Message [{order.ErrorMessage}]");
                            default:
                                DbManager.SaveMerchantOrder(req.ChargeId, customerId, confirmStatus: (int)OrderStatus.Failed, confirmReason: "Unknown order status");
                                throw new Exception("Unknown order status");
                        }
                    }

                    var dt1 = DbManager.SaveMerchantTransaction(-1, customerId, (int)OrderType.Settlement, req.ChargeId,
                        status: order.Status, transferId: order.TransferId, amount: processCardRequest.Amount);

                    if (dt1.Rows[0].Field<int>("retCode") == 1)
                        return new CreateSettleResponse { SettleResponse = "Failed", IsSuccessful = false, ErrorMessage = dt1.Rows[0].Field<string>("message") };

                    var r = new CreateSettleResponse { SettleResponse = "Settled", IsSuccessful = true };
                    return r;

                    #endregion
                }
                else
                    throw new ApplicationException($"ChargeID [{req.ChargeId}] not found!");
            }
            catch (ApplicationException)
            {
                throw;
            }
            catch (Exception e)
            {
                System.IO.File.AppendAllText(@"C:\log\PaymentGatewayError.txt",
                    $"{DateTime.Now} - SettleCharge Error\r\n{e}\r\n");
                throw;
            }
        }

        [Route("api/Payment/CreateRefund")]
        [HMACAuthentication]
        [HttpPost]
        public CreateRefundResponse CreateRefund(CreateRefundRequest req)
        {
            if (req.ChargeId < 1)
                throw new ApplicationException("Missing ChargeId");

            try
            {
                var dt = DbManager.GetClientCCOrder(req.ChargeId);

                if (dt.Rows.Count > 0)
                {
                    #region CC Order

                    ClientCCOrder clientCCOrder = new ClientCCOrder();
                    clientCCOrder.PopulateClientCCOrder(dt.Rows[0]);

                    if (string.IsNullOrEmpty(clientCCOrder.TransferID))
                        throw new ApplicationException("Order not settled!");

                    #endregion

                    int.TryParse(GetUserClaim(ClaimTypes.NameIdentifier), out int customerId);

                    var c = GetApiClient();
                    var acc = c.GetMasterAccount().GetAwaiter().GetResult();

                    var destCurrency = GetUserClaim("Coin");
                    var refundRq = new RefundOrderRequest()
                    {
                        OrderId = clientCCOrder.OrderID
                    };

                    var refundResp = c.RefundOrder(refundRq).GetAwaiter().GetResult();
                    if (!string.IsNullOrEmpty(refundResp.FailedReason))
                        throw new ApplicationException($"Refund failed. Reason - [{refundResp.FailedReason}]");

                    bool orderAccepted = false;
                    var order = c.GetRefundDetails(clientCCOrder.OrderID).GetAwaiter().GetResult();
                    while (!orderAccepted)
                    {
                        switch (order.Status)
                        {
                            case "COMPLETED":
                                orderAccepted = true;
                                break;
                            case "CREATED":
                                Thread.Sleep(3 * 1000);
                                order = c.GetRefundDetails(clientCCOrder.OrderID).GetAwaiter().GetResult();
                                break;
                            case "FAILED":
                                DbManager.SaveMerchantOrder(req.ChargeId, customerId, confirmStatus: (int)OrderStatus.Failed, confirmReason: order.FailedReason);
                                throw new Exception($"Refund Failed. Message [{order.FailedReason}]");
                            default:
                                DbManager.SaveMerchantOrder(req.ChargeId, customerId, confirmStatus: (int)OrderStatus.Failed, confirmReason: "Unknown order status");
                                throw new Exception("Unknown order status");
                        }
                    }

                    var dtMerchTrans = DbManager.SaveMerchantTransaction(-1, customerId, (int)OrderType.Refund, req.ChargeId);
                    if (dtMerchTrans.Rows[0].Field<int>("retCode") == 1)
                        return new CreateRefundResponse { RefundResponse = "Failed", IsSuccessful = false, ErrorMessage = dtMerchTrans.Rows[0].Field<string>("message") };

                    var r = new CreateRefundResponse() { RefundResponse = "Refunded", IsSuccessful = true };
                    return r;
                }
                else
                    throw new ApplicationException($"ChargeID [{req.ChargeId}] not found!");
            }
            catch (ApplicationException)
            {
                throw;
            }
            catch (Exception e)
            {
                System.IO.File.AppendAllText(@"C:\log\PaymentGatewayError.txt",
                    $"{DateTime.Now} - CreateRefund Error\r\n{e}\r\n");
                throw;
            }
        }


        [Route("api/Payment/GetData")]
        [HMACAuthentication]
        [HttpPost]
        public GetDataResponse GetData(GetDataRequest req)
        {
            if (!req.ClientId.Contains('.'))
                throw new ApplicationException("Invalid id");

            try
            {
                int.TryParse(req.ClientId.Split('.')[0], out int clientId);
                int.TryParse(req.ClientId.Split('.')[1], out int ccId);
                int.TryParse(GetUserClaim(ClaimTypes.NameIdentifier), out int customerId);

                var dt = DbManager.GetMerchantData(customerId, clientId, ccId);

                if (dt.Rows.Count > 0)
                {
                    var merchantData = new MerchantData();
                    merchantData.PopulateMerchantData(dt.Rows[0]);

                    return new GetDataResponse { MerchantData = merchantData, IsSuccessful = true };
                }

                return new GetDataResponse { ErrorMessage = "No data found", IsSuccessful = false };
            }
            catch (ApplicationException)
            {
                throw;
            }
            catch (Exception e)
            {
                System.IO.File.AppendAllText(@"C:\log\PaymentGatewayError.txt",
                    $"{DateTime.Now} - GetData Error\r\n{e}\r\n");
                throw;
            }
        }

        [Route("api/Payment/SetData")]
        [HMACAuthentication]
        [HttpPost]
        public SetDataResponse SetData(SetDataRequest req)
        {
            if (!ModelState.IsValid)
                throw new ApplicationException($"Model is not valid. [{string.Join("; ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage))}]");

            try
            {
                var binInfo = new BinLookup();
                var merchantCC = new MerchantCC();

                #region Bin

                int.TryParse(GetUserClaim(ClaimTypes.NameIdentifier), out int customerId);
                string ccFirst8 = req.Card.Number.GetFirst(8);
                string ccLast4 = req.Card.Number.GetLast(4);
                if (req.Card != null)
                {
                    var merchantDt = DbManager.GetMerchantCC(customerId, req.FirstName,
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

                VaultClient.IStorageKey ccKey = null;
                if (merchantCC.CCId == null)
                {
                    var vault = new VaultClient.DataManager(null)
                    {
                        AccessKey = ConfigurationManager.AppSettings.Get("VaultKey"),
                        Username = ConfigurationManager.AppSettings.Get("VaultUsername"),
                        Password = ConfigurationManager.AppSettings.Get("VaultPassword")
                    };
                    ccKey = vault.AddString($"{req.Card.Number}^{req.Card.Year}^{req.Card.Month}^{req.Card.Cvv}");
                }

                var ccExpDate = new DateTime(Convert.ToInt32(req.Card.Year), Convert.ToInt32(req.Card.Month), 1).AddMonths(1).AddDays(-1);

                var dt = DbManager.SaveMerchantData(customerId,
                    email: req.Email, firstName: req.FirstName, lastName: req.LastName, address1: req.Street1, city: req.City, state: req.State,
                    postalCode: req.PostalCode, countryCode: req.Country, phone: req.Phone, ccExpDt: ccExpDate, ccBin: ccFirst8,
                    ccBrand: binInfo.CardBrand, ccType: binInfo.CardType, ccCategory: binInfo.CardCategory, clientId: merchantCC.ClientId,
                    ccCountryCode: binInfo.CountryCode, ccCurrencyCode: binInfo.CurrencyCode, ccIssuer: binInfo.Issuer, ccId: merchantCC.CCId,
                    ccIssuerWebsite: binInfo.IssuerWebsite, ccIssuerPhone: binInfo.IssuerPhone, ccLast4: ccLast4, cc: ccKey?.EncodedKey);

                var r = dt.Rows.Count > 0 ?
                    new SetDataResponse
                    {
                        ClientId = $"{dt.Rows[0].Field<int>("clientID")}.{dt.Rows[0].Field<int>("ccID")}",
                        IsSuccessful = true
                    } :
                    new SetDataResponse { IsSuccessful = false };
                return r;
            }
            catch (ApplicationException)
            {
                throw;
            }
            catch (Exception e)
            {
                System.IO.File.AppendAllText(@"C:\log\PaymentGatewayError.txt",
                    $"{DateTime.Now} - SetData Error\r\n{e}\r\n");
                throw;
            }
        }



    }
}
