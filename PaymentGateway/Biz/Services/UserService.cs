#region using

using System;
using PaymentGateway.Biz.Model;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
//using Common.Services;

#endregion

namespace PaymentGateway.Biz.Services
{
    public class UserService : IUserService
    {
        public UserInfo GetUserByApiKey(string apiKey, string methodPath, string ipAddress)
        {
            var sqlParams = new List<SqlParameter>();
            sqlParams.Add(new SqlParameter("@key", apiKey));
            sqlParams.Add(new SqlParameter("@secret", DBNull.Value));
            sqlParams.Add(new SqlParameter("@method", methodPath));
            sqlParams.Add(new SqlParameter("@ipAddess", ipAddress));

            var CN = new SqlConnection(ConfigurationManager.ConnectionStrings["db"].ConnectionString);
            var ds = GlobalStaffing.DB.ExecuteDS(CN, "spLoginAPI", sqlParams.ToArray());

            switch (ds.Tables[0].Rows[0].Field<int>("code"))
            {
                case 0:
                    // OK
                    break;
                case 1:
                    return new UserInfo { ErrorMsg = ds.Tables[0].Rows[0].Field<string>("msg") };
            }

            var r = ds.Tables[1].Rows.Count > 0 ?
                new UserInfo
                {
                    Id = ds.Tables[1].Rows[0].Field<int>("id"),
                    ApiKey = ds.Tables[1].Rows[0].Field<string>("merchantApiKey"),
                    ApiSecret = ds.Tables[1].Rows[0].Field<string>("merchantApiSecret"),
                    Name = ds.Tables[1].Rows[0].Field<string>("name"),
                    Wallet = ds.Tables[1].Rows[0].Field<string>("wallet"),
                    Coin = ds.Tables[1].Rows[0].Field<string>("coin"),
                    FiatCode = ds.Tables[1].Rows[0].Field<string>("fiatCode"),
                    ThemeUrl = ds.Tables[1].Rows[0].Field<string>("url"),
                    IpAddress = ipAddress
                } :
                null;

            return r;
        }
    }
}