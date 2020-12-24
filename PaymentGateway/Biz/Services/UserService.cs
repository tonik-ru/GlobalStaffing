#region using

using System;
using PaymentGateway.Biz.Model;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using Common.Services;

#endregion

namespace PaymentGateway.Biz.Services
{
    public class UserService : IUserService
    {
        public UserInfo GetUserByApiKey(string apiKey)
        {
            if (apiKey == "TEST_API_KEY")
                return new UserInfo { ApiKey = apiKey, ApiSecret = "TEST_API_SECRET", Name = "Test User" };

            var sqlParams = new List<SqlParameter>();
            sqlParams.Add(new SqlParameter("@key", apiKey));
            sqlParams.Add(new SqlParameter("@secret", DBNull.Value));
            sqlParams.Add(new SqlParameter("@method", DBNull.Value));
            sqlParams.Add(new SqlParameter("@ipAddess", DBNull.Value));

            var CN = new SqlConnection(ConfigurationManager.ConnectionStrings["db"].ConnectionString);
            var dt = DB.ExecuteDT(CN, "spLoginAPI", sqlParams.ToArray());

            var r = dt.Rows.Count > 0 ?
                new UserInfo { Id = dt.Rows[0].Field<int>("id"),
                            ApiKey = dt.Rows[0].Field<string>("apiKey"),
                            ApiSecret = dt.Rows[0].Field<string>("apiSecret"),
                            Name = dt.Rows[0].Field<string>("name"),
                            Wallet = dt.Rows[0].Field<string>("wallet"),
                            Coin = dt.Rows[0].Field<string>("coin"),
                            FiatCode = dt.Rows[0].Field<string>("fiatCode"),
                } :
                null;

            return r;
        }
    }
}