using System.Configuration;
using System.Data;

namespace PaymentGateway.Models.BBA.Payments
{
    public class MerchantData
    {
        public void PopulateMerchantData(DataRow dataRow)
        {
            ClientID = $"{dataRow.Field<int>("id")}.{dataRow.Field<int>("ccID")}";
            Email = dataRow.Field<string>("email");
            FirstName = dataRow.Field<string>("firstName");
            LastName = dataRow.Field<string>("lastName");
            Address1 = dataRow.Field<string>("address1");
            Address2 = dataRow.Field<string>("address2");
            City = dataRow.Field<string>("city");
            State = dataRow.Field<string>("state");
            PostalCode = dataRow.Field<string>("postalCode");
            CountryCode = dataRow.Field<string>("countryCode");
            Phone = dataRow.Field<string>("phone");

            Brand = dataRow.Field<string>("brand");
            Type = dataRow.Field<string>("type");
            Category = dataRow.Field<string>("category");
            CurrencyCode = dataRow.Field<string>("currencyCode");
            Issuer = dataRow.Field<string>("issuer");
            IssuerWebsite = dataRow.Field<string>("issuerWebsite");
            IssuerPhone = dataRow.Field<string>("issuerPhone");
            IsCommercial = dataRow.Field<bool?>("commercial");
            IsPrepaid = dataRow.Field<bool?>("prepaid");
            IsPrepaid = dataRow.Field<bool?>("prepaid");

            var vault = new VaultClient.DataManager(null)
            {
                AccessKey = ConfigurationManager.AppSettings.Get("VaultKey"),
                Username = ConfigurationManager.AppSettings.Get("VaultUsername"),
                Password = ConfigurationManager.AppSettings.Get("VaultPassword")
            };

            var ccString = vault.GetString(0, new VaultClient.StorageKey(dataRow.Field<string>("cc")));
            Card = new DebitCard()
            {
                Number = ccString.Split('^')[0],
                Year = ccString.Split('^')[1],
                Month = ccString.Split('^')[2],
                Cvv = ccString.Split('^')[3]
            };
        }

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