using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicApi.Model
{
    public class UpdateCardRequest
    {
        public string account_token { get; set; }
        public string funding_token { get; set; }
        public string memo { get; set; }
        public int spend_limit { get; set; }
        public string spend_limit_duration { get; set; }
        public string auth_rule_token { get; set; }
        public string state { get; set; }
        public string pin { get; set; }
    }
}
