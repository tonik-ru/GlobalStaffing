namespace PaymentGatewayTester.Models
{
    public class TestSettings
    {
        public Settings GetTestSettings()
        {
            return Sett;
        }


        private Settings Sett => new Settings
        {
            GatewayUrl = "https://localhost:44338/",
            GatewayApiKey = "TEST_API_KEY1",
            GatewaySecret = "TEST_API_SECRET1",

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
            SetDataCardCvv = "123"
        };
    }
}
