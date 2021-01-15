using System.Configuration;
using System.Data;

namespace PaymentGatewayClient.Model
{
    public class MerchantData
    {
        public string ClientID { get; set; }
        public string Email { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Address1 { get; set; }
        public string Address2 { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string PostalCode { get; set; }
        public string CountryCode { get; set; }
        public string Phone { get; set; }
        public DebitCard Card { get; set; }
        public string Brand { get; set; }
        public string Type { get; set; }
        public string Category { get; set; }
        public string CurrencyCode { get; set; }
        public string Issuer { get; set; }
        public string IssuerWebsite { get; set; }
        public string IssuerPhone { get; set; }
        public bool? IsCommercial { get; set; }
        public bool? IsPrepaid { get; set; }
    }
}