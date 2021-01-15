using System;
using PaymentGatewayClient.Model;

namespace PaymentGatewayClient
{
    class Program
    {
        static void Main(string[] args)
        {
            try
            {
                var client = new ApiClient("https://localhost:44338/", "TEST_API_KEY1", "TEST_API_SECRET1");
                var r = client.CreateCharge(new { IVal = 10,
                                                    SVal = "20",
                                                    ClientUuid = Guid.NewGuid().ToString(),
                                                    FirstName = "Igor",
                                                    LastName = "Soshkin",
                                                    Amount = 0.5,
                                                    DestCurrency = "USDC",
                                                    Email = "swtest@mt2015.com",
                                                    Phone = "+12027953213",
                                                    Street1 = "65 Mayberry promenade",
                                                    Country = "US",
                                                    City = "Staten Island",
                                                    State = "NJ",
                                                    PostalCode = "10312",
                                                    Card = new
                                                    {
                                                        Number = "41111111111111",
                                                        Month = "11",
                                                        Year = "2025",
                                                        Cvv = "123"
                                                    }
                }).Result;

                var r1 = client.SettleCharge(new { IVal = 10,
                                                    SVal = "20",
                                                    ClientUuid = Guid.NewGuid().ToString(),
                                                    ChargeId = r.ChargeId
                }).Result;

                var createRefundRes = client.CreateRefund(new CreateRefundRequest()
                {
                    ChargeId = 2,
                    Amount = 1
                }).Result;


                var setDataRes = client.SetDataRequest(new SetDataRequest()
                {
                    FirstName = "Igor1",
                    LastName = "Soshkin1",
                    Email = "swtest@mt2015.com",
                    Phone = "+12027953213",
                    Street1 = "65 Mayberry promenade",
                    Country = "US",
                    City = "Staten Island",
                    State = "NJ",
                    PostalCode = "10312",
                    Card = new DebitCard()
                    {
                        Number = "41111111111111",
                        Month = "11",
                        Year = "2025",
                        Cvv = "123"
                    }
                }).Result;


                var getDataRes = client.GetDataRequest(new GetDataRequest()
                {
                    ClientId = setDataRes.ClientId
                }).Result;
                
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }

        }
        
    }
}