using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Principal;
using System.Web;

namespace PaymentGateway.Controllers.Auth
{
    public class GWUserIdentity : GenericIdentity
    {
        public Biz.Model.UserInfo UserInfo { get; }

        public GWUserIdentity(string name) : base(name)
        {
        }

        public GWUserIdentity(string name, Biz.Model.UserInfo userInfo) : base(name)
        {
            this.UserInfo = userInfo;
        }
    }
}