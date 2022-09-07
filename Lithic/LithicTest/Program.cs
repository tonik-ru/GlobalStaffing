using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicTest
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            var client = new LithicApi.ApiClient("de7227bd-53c3-447d-8b0d-d556281526c7", LithicApi.Model.EnvironmentType.Sandbox);
            var cards = await client.ListCards(null, 1, 10, DateTime.Today.AddDays(-100), DateTime.Today.AddDays(1));
            var c1 = await client.GetCard(cards.Data.First().Token);
            var c2 = await client.UpdateCard(null, c1.Token, null, null, 2000, LithicApi.Model.SpendLimitDuration.MONTHLY, null, null, null);
            var res = await client.ListAccounts(1, 10, DateTime.Today.AddDays(-100), DateTime.Today);
            var c3 = await client.ListTransactions(null, c1.Token, null, DateTime.Today.AddDays(-100), DateTime.Today.AddDays(1), 1, 10);
        }
    }
}