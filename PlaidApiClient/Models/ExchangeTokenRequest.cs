using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PlaidApiClient.Models
{
    public class ExchangeTokenRequest : RequestWithAuth
    {
        public string public_token { get; set; }
    }
}
