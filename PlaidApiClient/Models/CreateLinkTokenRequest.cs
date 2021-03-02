using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PlaidApiClient.Models
{
    public class CreateLinkTokenRequest : RequestWithAuth
    {
        public string client_name { get; set; }
        public string language { get; set; }
        public string[] country_codes { get; set; }
        public LinkTokenUser user { get; set; }
        public string[] products { get; set; }

    }

    public class LinkTokenUser
    {
        public string client_user_id { get; set; }

    }

    public class CreateLinkTokenResponse
    {
        public string link_token { get; set; }
        public DateTime expiration { get; set; }
        public string request_id { get; set; }
    }
}