#region using

using PaymentGateway.Controllers.Auth;
using PaymentGateway.Helpers;
using PaymentGateway.Models.BBA.Invoices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using GSCrypto = GlobalStaffingCrypto;
using GS = GlobalStaffing;
using System.Data;
using System.Security.Claims;

#endregion

namespace PaymentGateway.Controllers
{
    [ExceptionHandlerFilter]
    public class InvoicesController : ApiController
    { 
        private string GetUserClaim(string claimType)
        {
            var principal = Request.GetRequestContext().Principal as ClaimsPrincipal;
            var claim = principal?.Claims.First(c => c.Type == claimType);
            return claim?.Value;
        }

        #region Invoices

        [Route("api/Invoices/SaveInvoiceAndGetPayment")]
        [HMACAuthentication]
        [HttpPost]
        public SaveInvoiceAndGetPaymentResponse SaveInvoiceAndGetPayment(SaveInvoiceRequest req)
        {
            if (!ModelState.IsValid)
                throw new ApplicationException($"Model is not valid. [{string.Join("; ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage))}]");

            try
            {
                int.TryParse(GetUserClaim(ClaimTypes.NameIdentifier), out int customerId);

                var inv = SaveInvoice(customerId, req);
                if (inv.errors.Any())
                    return new SaveInvoiceAndGetPaymentResponse { IsSuccessful = false, ErrorMessage = string.Join(",", inv.errors) };

                System.Net.ServicePointManager.ServerCertificateValidationCallback += delegate { return true; };
                var payments = GS.restTransactions.RequestInvoicePayment(new GS.Customer { ID = customerId }, inv.invoice.id, null, Convert.ToDecimal(req.Invoice.items.Sum(i => double.Parse(i.price) * i.qty)));
                System.Net.ServicePointManager.ServerCertificateValidationCallback = null;
                return new SaveInvoiceAndGetPaymentResponse { IsSuccessful = true, SaveInvoiceResult = inv, InvoicePayments = payments };
            }
            catch (GS.gsException e)
            {
                return new SaveInvoiceAndGetPaymentResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "SaveInvoiceAndGetPayment", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }

        private GS.SaveInvoiceResult SaveInvoice(int customerId, SaveInvoiceRequest req)
        {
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

                req.Invoice.toCustomerID = customerId;
                req.Invoice.toAccountID = customerPrimaryAccount;
                req.Invoice.addressID = addressId;
                req.Invoice.publicInvoiceID = invoice.publicInvoiceID;
                req.Invoice.publicURL = invoice.publicURL;

                var saveInvRes = GS.restTransactions.SaveInvoice(req.Invoice);
                return saveInvRes;
            }
            else
                throw new Exception("Customer not exists!");
        }

        [Route("api/Invoices/SaveInvoicePayment")]
        [HMACAuthentication]
        [HttpPost]
        public SaveInvoicePaymentResponse SaveInvoicePayment(SaveInvoicePaymentRequest req)
        {
            if (!ModelState.IsValid)
                throw new ApplicationException($"Model is not valid. [{string.Join("; ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage))}]");

            try
            {
                GS.restTransactions.SaveSelectedInvoicePayment(new GS.SaveSelectedInvoicePaymentInput
                {
                    publicID = req.SaveSelectedInvoicePaymentInput.publicID,
                    coinCode = req.SaveSelectedInvoicePaymentInput.coinCode,
                    network = req.SaveSelectedInvoicePaymentInput.network,
                    walletAddress = req.SaveSelectedInvoicePaymentInput.walletAddress
                });
                return new SaveInvoicePaymentResponse { InvoicePaymentResponse = "Invoice Marked Paid", IsSuccessful = true };
            }
            catch (GS.gsException e)
            {
                return new SaveInvoicePaymentResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "SaveInvoicePayment", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }


        [Route("api/Invoices/GetInvoices")]
        [HMACAuthentication]
        [HttpPost]
        public GetInvoicesResponse GetInvoices(GetInvoicesRequest req)
        {
            if (!ModelState.IsValid)
                throw new ApplicationException($"Model is not valid. [{string.Join("; ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage))}]");

            if (req.GetInvoicesInput.details)
                throw new ApplicationException("Details data is not supported!");

            try
            {
                int.TryParse(GetUserClaim(ClaimTypes.NameIdentifier), out int customerId);

                var resp = GS.restTransactions.GetInvoices(new GS.Customer { ID = customerId }, req.GetInvoicesInput);
                return new GetInvoicesResponse { InvocesResult = resp, IsSuccessful = true };
            }
            catch (GS.gsException e)
            {
                return new GetInvoicesResponse { IsSuccessful = false, ErrorMessage = e.Message };
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "GetInvoices", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }

        #endregion

    }
}