using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace PaymentGateway.Biz.Model
{
    public class UserInfo
    {
        public int Id { get; set; }
        public string ApiKey { get; set; }
        public string ApiSecret { get; set; }
        public string Name { get; set; }
    }
}