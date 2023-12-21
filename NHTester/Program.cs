using Nicehash.Api;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NHTester
{
    internal class Program
    {
        private static long ConvertToUnixTime(DateTime date)
        {
            return (long)(date - new DateTime(1970, 1, 1)).TotalMilliseconds;
        }

        private static DateTime ConvertFromUnixTime(long val)
        {
            return new DateTime(1970, 1, 1).AddMilliseconds(val);
        }

        static void Main(string[] args)
        {
            var conf = new Nicehash.Client.Configuration();
            //conf.ApiKey["apiKey"] = "92a96595-4455-4d25-b81d-a522cfadd903";
            //conf.ApiKey["X-API-Key"] = "92a96595-4455-4d25-b81d-a522cfadd903";
            //conf.ApiKey["apiSecret"] = "c261d2a2-a306-4471-814a-c246b488f7c856b54325-bee4-4260-886f-41679c12d44b";
            //conf.ApiKey["orgId"] = "51441745-2c18-4941-b0df-5c744700a9db";

            //conf.ApiKey["apiKey"] = "d48da7bb-ef58-46da-abad-e798e515b663";
            //conf.ApiKey["X-API-Key"] = "d48da7bb-ef58-46da-abad-e798e515b663";
            //conf.ApiKey["apiSecret"] = "fd34cefa-ca48-412d-a3b3-190c17373f1f472df043-d1f9-41cb-bded-436113cbb74d";
            //conf.ApiKey["orgId"] = "f91e9410-432e-448d-ad64-e989f858e5f3";

            conf.ApiKey["apiKey"] = "6073020e-f011-40ee-a5dc-a0574c97f2dd";
            conf.ApiKey["X-API-Key"] = "6073020e-f011-40ee-a5dc-a0574c97f2dd";
            conf.ApiKey["apiSecret"] = "fd2d2dbd-d625-4242-b6af-aa0d0e3e1a6277bca2a7-d111-43f2-a9bd-8030fdea0c41";
            conf.ApiKey["orgId"] = "66997190-82ff-44a7-a8aa-81658f9de537";

            var accApi = new AccountingApi(conf);
            var rc = new ReportsApi(conf);
            var mp = new MinerPrivateApi(conf);

            var r7 = mp.GetRigs(null);
            var r6 = mp.GetActiveWorkers();

            var r10 = mp.GetRigStatsAlgo1(r6.Workers[0].RigName, 0);

            foreach (var r in r10.Data)
            {
                var dt = ConvertFromUnixTime((long)r[0]);
                Console.WriteLine($"{dt} {r[2]}");
            }
            var r9 = mp.GetRigStatsHistory(null);//, ConvertToUnixTime(new DateTime(2023, 10, 25)));
            var r5 = mp.GetRigStatsData();
            //var r3 = mp.GetMinersAndAlgos();
            var r1 = accApi.GetAllAccountBalances();
            var r2 = rc.GetUserReportsForOrganization();

        }
    }
}
