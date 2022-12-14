using LithicApi.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicTest
{
    internal class Program
    {
        //bba sandbox
        const string account_token = "40d736d5-17c0-4057-8d90-7d5bbdc7aefa";
        const string apiKey = "3c23c32c-d0a6-42ff-86fb-6f7758317307";

        //t1 sandbox
        //const string account_token = "c58520be-479a-460a-89c5-dc6ad63088cf";
        //const string apiKey = "09eccd53-9145-450c-bba0-e2975a50e0a2";


        //const string account_token = "c979d22e-e009-4ed0-bbdd-23a9d01311fb";
        //const string account_holder_token = "cef3b5a5-838f-451f-b4b9-79a01fd15473";

        //bba production
        //const string apiKey = "0a317a83-4ccb-485d-9477-4d63158a8087";

        static LithicApi.ApiClient GetClient()
        {
            var client = new LithicApi.ApiClient(apiKey, LithicApi.Model.EnvironmentType.Sandbox);
            return client;
        }

        static async Task CreateAuthRule()
        {
            var client = GetClient();
            var r = new CreateAuthRuleRequest
            {
                //AccountTokens = new List<string> { account_token },
                BlockedCountries = new List<string> { "USA" },
                ProgramLevel = true
            };
            var r1 = await client.CreateAuthRule(r);
        }

        static async Task Main(string[] args)
        {
            //await CreateAuthRule();

            var client = GetClient();
            var authRules = await client.ListAuthRules(10);



            var r2 = await client.ListAccountsV2(1, DateTime.Today.AddYears(-1), DateTime.Today);
            do
            {
                foreach (var d in r2.CurData.Data)
                    Console.WriteLine(d.Token);
            } while (await r2.Read());

            var acc = await CreateAccount();
            var card1 = await CreateCard(account_token);

            var fundingSources = await client.ListFundingSources();
            var r1 = await client.ListAccounts(1, 100, DateTime.Today.AddYears(-1), DateTime.Today);
            var cards = await client.ListCards(account_token, 1, 10, DateTime.Today.AddDays(-100), DateTime.Today.AddDays(1));
            var c1 = await client.GetCard(cards.Data.First().Token);
            var c2 = await client.UpdateCard(null, c1.Token, null, null, 2000, LithicApi.Model.SpendLimitDuration.MONTHLY, null, null, null);
            var res = await client.ListAccounts(1, 10, DateTime.Today.AddDays(-100), DateTime.Today);
            var c3 = await client.ListTransactions(null, c1.Token, null, DateTime.Today.AddDays(-100), DateTime.Today.AddDays(1), 1, 10);
        }

        static async Task<LithicApi.Model.CreateAccountHolderResponse> CreateAccount()
        {
            var client = GetClient();
            var r = await client.CreateAccountHolder(new LithicApi.Model.CreateAccountHolderKYCRequest
            {
                individual = new LithicApi.Model.BeneficialOwnerIndividualsObject
                {
                    first_name = "Nick",
                    last_name = "Soshkin",
                    dob = new DateTime(1978, 07, 1),
                    phone_number = "+19175331867",
                    email = "xishnik19@yahoo.com",
                    government_id = "073-78-5316",
                    Address = new LithicApi.Model.AddressObject
                    {
                        Address1 = "7 wells pl Unit A",
                        PostalCode = "32164",
                        City = "Palm Coast",
                        State = "FL",
                        Country = "USA"
                    }
                }
            });
            return r;
        }

        static async Task<object> CreateCard(string accountToken)
        {
            var client = GetClient();
            var res = await client.CreateCard(new LithicApi.Model.CreateCardRequest
            {
                AccountToken = accountToken,
                Type = LithicApi.Model.CardType.VIRTUAL,
                Memo = "Test card",
                State = LithicApi.Model.CardState.OPEN,
                //FundingToken = "f29c788f-7520-43d6-8074-af16f00b1743"
            });
            return res;
        }
    }
}