using System;
using System.Configuration;
using System.Data;

namespace PaymentGateway.Models.BBA.Payments
{
    public class ClientCCOrder
    {
        public void PopulateClientCCOrder(DataRow dataRow)
        {
            Id = dataRow.Field<int>("id");
            CustomerID = dataRow.Field<int?>("customerID");
            CreateDate = dataRow.Field<DateTime?>("createDate");
            OrderID = dataRow.Field<string>("orderID");

            ConfirmStatus = dataRow.Field<byte?>("confirmStatus");
            ConfirmReason = dataRow.Field<string>("confirmReason");
            ConfirmDate = dataRow.Field<DateTime?>("confirmDate");

            OrderStatus = dataRow.Field<string>("status");
            TransferID = dataRow.Field<string>("transferID");

            Amount = dataRow.Field<decimal?>("amount");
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
            WalletOrderId = dataRow.Field<string>("walletOrderId");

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


        public int Id { get; set; }
        public int? CustomerID { get; set; }
        public DateTime? CreateDate { get; set; }
        public string OrderID { get; set; }
        public byte? ConfirmStatus { get; set; }
        public string ConfirmReason { get; set; }
        public DateTime? ConfirmDate { get; set; }
        public string OrderStatus { get; set; }
        public string TransferID { get; set; }
        public decimal? Amount { get; set; }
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
        public string WalletOrderId { get; set; }
        public DebitCard Card { get; set; }
    }
}