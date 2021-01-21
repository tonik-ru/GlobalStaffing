using System.Xml.Serialization;

namespace PaymentGatewayTester
{
    public class Settings
    {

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

        #region Settle Charge

        public string SettleChargeChargeId { get; set; }
        [XmlIgnore] public string SettleChargeResponse { get; set; }

        #endregion

        #region Create Refund

        public string CreateRefundChargeId { get; set; }
        public string CreateRefundAmount { get; set; }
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

    }
}
