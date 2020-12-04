using PaymentGateway.Biz.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace PaymentGateway.Biz.Services
{
    public interface IUserService
    {
        UserInfo GetUserByApiKey(string apiKey);
    }
}