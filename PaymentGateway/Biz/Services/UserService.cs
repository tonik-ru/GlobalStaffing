using PaymentGateway.Biz.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace PaymentGateway.Biz.Services
{
    public class UserService : IUserService
    {
        public UserInfo GetUserByApiKey(string apiKey)
        {
            if (apiKey == "TEST_API_KEY")
                return new UserInfo { ApiKey = apiKey, ApiSecret = "TEST_API_SECRET", Name = "Test User" };
            return null;
        }
    }
}