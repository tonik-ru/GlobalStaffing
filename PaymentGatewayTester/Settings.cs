using PaymentGatewayTester.Models;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace PaymentGatewayTester
{
    public class Settings
    {
        public Settings()
        {
            SaveInvoiceAndGetPaymentItems = new List<InvoiceItem>();
        }


        #region Settings

        public string GatewayUrl { get; set; }
        public string GatewayApiKey { get; set; }
        public string GatewaySecret { get; set; }

        #endregion

        #region Create Charge

        public string CreateChargeAmount { get; set; }
        public string CreateChargeEmail { get; set; }
        public string CreateChargeFirstName { get; set; }
        public string CreateChargeCity { get; set; }
        public string CreateChargePhone { get; set; }
        public string CreateChargeStreet1 { get; set; }
        public string CreateChargeStreet2 { get; set; }
        public string CreateChargeCountry { get; set; }
        public string CreateChargeState { get; set; }
        public string CreateChargePostalCode { get; set; }
        public string CreateChargeLastName { get; set; }
        public string CreateChargeCardNumber { get; set; }
        public string CreateChargeCardYear { get; set; }
        public string CreateChargeCardMonth { get; set; }
        public string CreateChargeCardCvv { get; set; }
        [XmlIgnore] public string CreateChargeResponse{ get; set; }

        #endregion

        #region Auth Charge
        public int AuthChargeId { get; set; }
        public string AuthSms { get; set; }
        public string AuthCard2fa { get; set; }
        [XmlIgnore] public string AuthChargeResponse { get; set; }
        #endregion

        #region Settle Charge

        public string SettleChargeChargeId { get; set; }
        [XmlIgnore] public string SettleChargeTrackUrl { get; set; }
        [XmlIgnore] public string SettleChargeResponse { get; set; }

        #endregion

        #region Get Refund Details

        public string GetRefundDetailsChargeId { get; set; }
        [XmlIgnore] public string GetRefundDetailsResponse { get; set; }

        #endregion

        #region Create Refund

        public string CreateRefundChargeId { get; set; }
        [XmlIgnore] public string CreateRefundResponse { get; set; }

        #endregion

        #region Get Data

        public string GetDataClientId { get; set; }
        [XmlIgnore] public string GetDataResponse { get; set; }

        #endregion

        #region Set Data

        public string SetDataEmail { get; set; }
        public string SetDataFirstName { get; set; }
        public string SetDataCity { get; set; }
        public string SetDataPhone { get; set; }
        public string SetDataStreet1 { get; set; }
        public string SetDataStreet2 { get; set; }
        public string SetDataCountry { get; set; }
        public string SetDataState { get; set; }
        public string SetDataPostalCode { get; set; }
        public string SetDataLastName { get; set; }
        public string SetDataCardNumber { get; set; }
        public string SetDataCardYear { get; set; }
        public string SetDataCardMonth { get; set; }
        public string SetDataCardCvv { get; set; }
        [XmlIgnore] public string SetDataResponse { get; set; }

        #endregion

        #region Save Invoice And Get Payment

        public string SaveInvoiceAndGetPaymentFirstName { get; set; }
        public string SaveInvoiceAndGetPaymentLastName { get; set; }
        public string SaveInvoiceAndGetPaymentEmail { get; set; }
        public string SaveInvoiceAndGetPaymentPhone { get; set; }
        public string SaveInvoiceAndGetPaymentCity { get; set; }
        public string SaveInvoiceAndGetPaymentStreet1 { get; set; }
        public string SaveInvoiceAndGetPaymentStreet2 { get; set; }
        public string SaveInvoiceAndGetPaymentCountry { get; set; }
        public string SaveInvoiceAndGetPaymentState { get; set; }
        public string SaveInvoiceAndGetPaymentPostalCode { get; set; }
        public string SaveInvoiceAndGetPaymentCardNumber { get; set; }
        public string SaveInvoiceAndGetPaymentCardYear { get; set; }
        public string SaveInvoiceAndGetPaymentCardMonth { get; set; }
        public string SaveInvoiceAndGetPaymentCardCvv { get; set; }
        public string SaveInvoiceAndGetPaymentDueDate { get; set; }
        public string SaveInvoiceAndGetPaymentInvoiceDate { get; set; }
        public string SaveInvoiceAndGetPaymentExpirationDate { get; set; }
        public List<InvoiceItem> SaveInvoiceAndGetPaymentItems { get; set; }
        [XmlIgnore] public InvoiceItem SaveInvoiceAndGetPaymentSelectedItem { get; set; }
        [XmlIgnore] public string SaveInvoiceAndGetPaymentResponse { get; set; }

        #endregion

        #region Save Invoice Payment

        public int SaveInvoicePaymentInvoiceId { get; set; }
        public string SaveInvoicePaymentCoinCode { get; set; }
        public string SaveInvoicePaymentNetwork { get; set; }
        [XmlIgnore] public string SaveInvoicePaymentResponse { get; set; }

        #endregion
    }
}
