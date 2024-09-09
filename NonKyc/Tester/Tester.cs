using NonKycApi;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tester
{
    public class Tester
    {
        public async Task Test1()
        {
            var c = new Client(new System.Net.Http.HttpClient());
            c.ApiKey = "eddcbf66757e91883e2caadfb69c6a26";
            c.ApiSecret = "b78c12baaf9e18682b742b30543fbb754a3d734c2df2c4d0";
            var wd2 = await c.GetwithdrawalsAsync(null, 10, 0);
            var wd1 = await c.CreatewithdrawalAsync(new Body4 { Ticker = "BEL", Address = "BJYS52A1M1CFYM8uEwTw9p1M5CQJLQnuca", Quantity = "27", Paymentid = Guid.NewGuid().ToString() });


            var oid = Guid.NewGuid().ToString();
            var o2 = await c.GetordersAsync("BEL/USDT", "filled", 10, 0);
            var r1 = await c.GetorderAsync("b066869f-71a6-4414-80f8-6af7bbeebb5f");
            var allTrades = await c.GettradesAsync("BEL/USDT", 10, 0);
            var orderTrades = allTrades.Where(x => x.Orderid == "66d5602ef1c2385a91c8be5f").ToList();

            var trade = await c.CreateorderAsync(new Body
            {
                Quantity = $"{1}",
                Side = BodySide.Sell,
                Symbol = "BEL/USDT",
                Type = BodyType.Market,
                UserProvidedId = oid
            });


            var trades = await c.GettradesAsync(null, 100, 0);
            var wdd = await c.GetlistAsync();
            var ls1 = await c.Getlist2Async();
            var pairs = await c.PairsAsync();
            var sum = await c.SummaryAsync();
            var tickers = await c.TickersAsync();
            var dps = await c.GetdepositsAsync(null, 100, 0);
        }
    }
}
