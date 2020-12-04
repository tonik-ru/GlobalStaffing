using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace PaymentGateway.Biz.Services
{
    public class ServiceLocator
    {
        public static IUserService GetUserService()
        {
            return new UserService();
        }
    }
}