using System;
using System.Collections.Generic;

namespace PaymentGatewayTester.Models
{
    public class TestSettings
    {
        public Settings GetTestSettings()
        {
            return Sett;
        }

        public static InvoiceItem InvoiceItem => new InvoiceItem
        {
            Description = "Test Item 1",
            Note = "Note 1",
            Price = 10,
            Qty = 1
        };

        private Settings Sett => new Settings
        {
            GatewayUrl = "https://merchant.globalstaffing.io/",//"https://localhost:44338/",
            GatewayApiKey = "da68a48a-e924-4bd1-b76e-708fc9d41488",//"TEST_API_KEY1",
            GatewaySecret = "5owjEzSpR2KN3l63c3EgptXJhNQovOaJd4B43S3QSWk3",//"TEST_API_SECRET1",

            CreateChargeAmount = "0.5",
            CreateChargeFirstName = "Igor",
            CreateChargeLastName = "Soshkin",
            CreateChargeEmail = "swtest@mt2015.com",
            CreateChargePhone = "+12027953213",
            CreateChargeStreet1 = "65 Mayberry promenade",
            CreateChargeCountry = "US",
            CreateChargeCity = "Staten Island",
            CreateChargeState = "NJ",
            CreateChargePostalCode = "10312",
            CreateChargeCardNumber = "41111111111111",
            CreateChargeCardMonth = "11",
            CreateChargeCardYear = "2025",
            CreateChargeCardCvv = "123",

            SetDataFirstName = "Igor",
            SetDataLastName = "Soshkin",
            SetDataEmail = "swtest@mt2015.com",
            SetDataPhone = "+12027953213",
            SetDataStreet1 = "65 Mayberry promenade",
            SetDataCountry = "US",
            SetDataCity = "Staten Island",
            SetDataState = "NJ",
            SetDataPostalCode = "10312",
            SetDataCardNumber = "41111111111111",
            SetDataCardMonth = "11",
            SetDataCardYear = "2025",
            SetDataCardCvv = "123",

            SaveInvoiceAndGetPaymentInvoiceDate = $"{DateTime.Now}",
            SaveInvoiceAndGetPaymentDueDate = $"{DateTime.Now.AddDays(1)}",
            SaveInvoiceAndGetPaymentExpirationDate = $"{DateTime.Now.AddDays(2)}",
            SaveInvoiceAndGetPaymentFirstName = "Igor",
            SaveInvoiceAndGetPaymentLastName = "Soshkin",
            SaveInvoiceAndGetPaymentEmail = "swtest@mt2015.com",
            SaveInvoiceAndGetPaymentPhone = "+12027953213",
            SaveInvoiceAndGetPaymentStreet1 = "65 Mayberry promenade",
            SaveInvoiceAndGetPaymentCountry = "US",
            SaveInvoiceAndGetPaymentCity = "Staten Island",
            SaveInvoiceAndGetPaymentState = "NJ",
            SaveInvoiceAndGetPaymentPostalCode = "10312",
            SaveInvoiceAndGetPaymentCardNumber = "41111111111111",
            SaveInvoiceAndGetPaymentCardMonth = "11",
            SaveInvoiceAndGetPaymentCardYear = "2025",
            SaveInvoiceAndGetPaymentCardCvv = "123",

            SaveInvoiceAndGetPaymentItems = new List<InvoiceItem> {
                new InvoiceItem {Description = "Test item 1", Price = 5.20, Qty = 1, Note = "Note 1"},
                new InvoiceItem {Description = "Test item 2", Price = 7.30, Qty = 1, Note = "Note 2"}
            }
        };
    }
}
