#region using

using PaymentGateway.Controllers.Auth;
using PaymentGateway.Models;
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


        #region Invoices

        [Route("api/Payment/SaveInvoiceAndGetPayment")]
        [HMACAuthentication]
        [HttpPost]
        public SaveInvoiceAndGetPaymentResponse SaveInvoiceAndGetPayment(SaveInvoiceRequest req)
        {
            if (!ModelState.IsValid)
                throw new ApplicationException($"Model is not valid. [{string.Join("; ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage))}]");

            var inv = SaveInvoice(req);
            var payments = RequestInvoicePayment(new RequestInvoicePaymentRequest { InvoiceId = inv.InvoiceId, AmountFiat = req.Items.Sum(i => i.Price * i.Qty) });

            return new SaveInvoiceAndGetPaymentResponse { IsSuccessful = true, InvoiceId = inv.InvoiceId, InvoicePayments = payments.InvoicePayments };
        }

        private SaveInvoiceResponse SaveInvoice(SaveInvoiceRequest req)
        {
            try
            {
                int.TryParse(GetUserClaim(ClaimTypes.NameIdentifier), out int customerId);

                var customerAddressesDt = DbManager.GetAddresses(customerId);
                if (customerAddressesDt.Rows.Count > 0)
                {
                    var address = customerAddressesDt.AsEnumerable()
                        .FirstOrDefault(a => string.Equals(a.Field<string>("name"), $"{req.FirstName} {req.LastName}")
                                && string.Equals(a.Field<string>("address1"), req.Street1)
                                && string.Equals(a.Field<string>("address2"), req.Street2)
                                && string.Equals(a.Field<string>("country"), req.Country)
                                && string.Equals(a.Field<string>("city"), req.City)
                                && string.Equals(a.Field<string>("state"), req.State)
                                && string.Equals(a.Field<string>("zip"), req.PostalCode)
                        );

                    int addressId = 0;

                    if (address == null)
                    {
                        var dbAddress = DbManager.SaveAddress(-1, customerId, 1, $"{req.FirstName} {req.LastName}", req.Phone, req.Email,
                            req.Street1, req.Street2, req.Country, req.City, req.State, req.PostalCode);
                        GS.SessionBasket.set_Addresses(customerId, null);
                        addressId = dbAddress.Rows[0].Field<int>("id");
                    }
                    else
                        addressId = address.Field<int>("id");

                    int customerPrimaryAccount = DbManager.GetCustomerPrimaryAccount(customerId);

                    GS.InvoiceV2 invoice = new GS.InvoiceV2();

                    var dbInvoice = DbManager.SaveInvoice(-1, customerId, invoice.publicInvoiceID, addressId: addressId, invoiceType: 1, dueDate: req.DueDate,
                        expirationDate: req.ExpirationDate, invoiceDate: req.InvoiceDate, toAccountId: customerPrimaryAccount);

                    var resp = new SaveInvoiceResponse();
                    resp.InvoiceId = dbInvoice.Rows[0].Field<int>("id");

                    foreach (var item in req.Items)
                    {
                        var dbItem = DbManager.SaveInvoiceLine(-1, resp.InvoiceId, item.Description, item.Qty, item.Note, item.Price);
                    }

                    resp.IsSuccessful = true;
                    return resp;
                }
                else
                    throw new Exception("Customer not exists!");
            }
            catch (ApplicationException)
            {
                throw;
            }
            catch (Exception e)
            {
                System.IO.File.AppendAllText(@"C:\log\PaymentGatewayError.txt",
                    $"{DateTime.Now} - SaveInvoice Error\r\n{e}\r\n");
                throw;
            }
        }

        private RequestInvoicePaymentResponse RequestInvoicePayment(RequestInvoicePaymentRequest req)
        {
            try
            {
                if (req.AmountFiat <= 0)
                    throw new Exception("Invalid Amount");

                int.TryParse(GetUserClaim(ClaimTypes.NameIdentifier), out int customerId);
                var invoices = LoadInvoices(req.InvoiceId, customerId, null);
                if (invoices.Any())
                {
                    var inv = invoices[0];
                    if (inv.invoiceStatus == GS.InvoiceV2.eInvoiceStatus.WaitingPayment)
                        throw new Exception("Waiting for payment");

                    var r = new GSCrypto.ExchangeService.CreateExchangeTaskRequestV2
                    {
                        ClientId = customerId,
                        ExchangeInfo = new GSCrypto.ExchangeService.ExchangeAccountAuth
                        {
                            Exchange = GSCrypto.ExchangeService.Exchange.Binance,
                            ExchangeAccountToUse = GSCrypto.ExchangeService.ExchangeAccountUseType.UseCarousel
                        },
                        Input = new GSCrypto.ExchangeService.AssetAmount
                        {
                            Amount = 0,
                            Asset = new GSCrypto.ExchangeService.AssetInfo { Asset = GlobalStaffingCrypto.ExchangeService.Asset.USDC }
                        },
                        Output = new GSCrypto.ExchangeService.AssetOutput
                        {
                            Amount = new GSCrypto.ExchangeService.AssetAmount
                            {
                                Amount = Convert.ToDecimal(req.AmountFiat),
                                Asset = new GSCrypto.ExchangeService.AssetInfo
                                {
                                    Asset = GSCrypto.ExchangeService.Asset.USDC,
                                    ContractAddress = ""
                                }
                            },
                            FeesIncluded = false,
                            Network = inv.toNetwork,
                            OutputAddress = inv.toWalletAddress,
                            NominatedIn = new GSCrypto.ExchangeService.AssetInfo
                            {
                                Asset = GSCrypto.ExchangeService.Asset.USDC,
                                ContractAddress = ""
                            }
                        },
                        TaskDestination = GSCrypto.ExchangeService.TaskDestination.Auto,
                        Urgency = GSCrypto.ExchangeService.ExchangeUrgency.Level4,
                        WithdrawDelay = new TimeSpan(),
                        UseSecondExchange = false,
                        RefundAmount = 0,
                        FundsSource = GSCrypto.ExchangeService.FundsSource.AwaitDeposit,
                        CardProvider = GSCrypto.ExchangeService.CardProvider.None
                    };


                    var coins = DefaultData.GetDefaultInvoiceCurrencyCoins();
                    var xx = new GSCrypto.ExchangeService.CreateExchangeTaskForInvoiceRequest
                    {
                        ExchangeRequest = r,
                        ExternalInvoice = new GSCrypto.ExchangeService.ExternalInvoice
                        {
                            AvailableCurrencies = coins.ToArray(),
                            Id = inv.id.ToString(),
                            AmountSuffix = inv.id
                        }
                    };

                    // Could not establish trust relationship for the SSL/TLS secure channel with authority
                    System.Net.ServicePointManager.ServerCertificateValidationCallback += delegate { return true; };
                    var client = new GSCrypto.ExchangeService.TokensExchangeServiceClient();
                    var response = client.CreateExchangeTaskForInvoice(xx);

                    var output = new List<InvoiceCoin>();
                    var allCoins = System.Threading.Tasks.Task.Run(async () =>
                    {
                        return await GS.SessionBasket.AllCoins();
                    }).GetAwaiter().GetResult();

                    var dt = DbManager.SaveInvoice(inv.id, customerId, response.ExchangeTaskId, 1);

                    foreach (var x in response.Currencies)
                    {
                        var c = allCoins.FirstOrDefault(z =>
                        {
                            switch (x.Asset.Asset)
                            {
                                case GSCrypto.ExchangeService.Asset.BTC:
                                    return z.CoinCode == "BTC";
                                case GSCrypto.ExchangeService.Asset.ETH:
                                    return z.CoinCode == "ETH";
                                case GSCrypto.ExchangeService.Asset.USDC:
                                    return z.CoinCode == "USDC";
                                case GSCrypto.ExchangeService.Asset.USDT:
                                    return z.CoinCode == "USDT";
                                default:
                                    return false;
                            };
                        });

                        var invPaymentDt = DbManager.SaveInvoicePaymentMethod(-1, inv.id, c.CoinCode, x.Network, x.ExactAmount);

                        var coin = output.FirstOrDefault(z => z.CoinCode == c.CoinCode);
                        if (coin == null)
                        {
                            coin = new InvoiceCoin { CoinCode = c.CoinCode, Currencies = new List<InvoiceCurrency>() };
                            output.Add(coin);
                        }

                        coin.Currencies.Add(new InvoiceCurrency
                        {
                            CoinCode = c.CoinCode,
                            Amount = Convert.ToDouble(x.ExactAmount),
                            AmountFormatted = Convert.ToDouble(x.ExactAmount / Convert.ToDecimal(Math.Pow(10, c.Decimals))),
                            DepositAddress = x.DepositAddress,
                            Network = x.Network,
                            NetworkName = x.NetworkName,
                            ExpireInSeconds = 15 * 60
                        });
                    }

                    return new RequestInvoicePaymentResponse { InvoicePayments = output, IsSuccessful = true };
                }
                else
                {
                    throw new Exception($"Invoice not found!");
                }
            }
            catch (ApplicationException)
            {
                throw;
            }
            catch (Exception e)
            {
                System.IO.File.AppendAllText(@"C:\log\PaymentGatewayError.txt",
                    $"{DateTime.Now} - RequestInvoicePayment Error\r\n{e}\r\n");
                throw;
            }
        }

        [Route("api/Payment/SaveInvoicePayment")]
        [HMACAuthentication]
        [HttpPost]
        public SaveInvoicePaymentResponse SaveInvoicePayment(SaveInvoicePaymentRequest req)
        {
            if (!ModelState.IsValid)
                throw new ApplicationException($"Model is not valid. [{string.Join("; ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage))}]");

            try
            {
                int.TryParse(GetUserClaim(ClaimTypes.NameIdentifier), out int customerId);

                var invoices = LoadInvoices(req.InvoiceId, customerId, null);
                if (invoices.Any())
                {
                    DbManager.SaveInvoiceSelectedPaymentMethod(invoices[0].publicInvoiceID, req.CoinCode, req.Network);
                    return new SaveInvoicePaymentResponse { InvoicePaymentResponse = "Invoice Marked Paid", IsSuccessful = true };
                }
                else
                {
                    throw new Exception($"Invoice not found!");
                }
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

        private static List<GS.InvoiceV2> LoadInvoices(int invoiceId, int? customerId, string publicInvoiceId)
        {
            if (customerId == null && string.IsNullOrEmpty(publicInvoiceId))
            {
                throw new Exception("Data missing");
            }

            var DS = DbManager.GetInvoiceForPayment(customerId, invoiceId, publicInvoiceId);

            var invoices = new List<GS.InvoiceV2>();
            foreach (DataRow row in DS.Tables["Invoice"].Rows)
            {
                var inv = new GS.InvoiceV2(row, null, invoiceId > 0 || !string.IsNullOrEmpty(publicInvoiceId) ? true : false);
                invoices.Add(inv);
            }

            return invoices;
        }

        #endregion
    }
}
