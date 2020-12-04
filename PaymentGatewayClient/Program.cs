using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PaymentGatewayClient
{
    class Program
    {
        static void Main(string[] args)
        {
            var client = new ApiClient("https://localhost:44338/", "TEST_API_KEY", "TEST_API_SECRET");
            var r = client.CreateCharge(new { IVal = 10, SVal = "20", ClientUuid = Guid.NewGuid().ToString() }).Result;
        }
    }
}