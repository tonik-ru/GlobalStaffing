using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PlaidApiClient.Models
{
    public class CreateAccessTokenRequest : RequestWithAuth
    {
        public string access_token { get; set; }
        public string account_id { get; set; }
        public string processor { get; set; }
    }

    public class CreateAccessTokenResponse
    {
        public string processor_token { get; set; }
        public string request_id { get; set; }
    }
}
