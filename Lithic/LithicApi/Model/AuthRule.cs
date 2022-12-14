using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicApi.Model
{
    public class AuthRuleResponse : PagedResponse<AuthRule>
    {
    }

    public class AuthRule
    {
        public string token { get; set; }
        public string state { get; set; }
        public string[] previous_auth_rule_tokens { get; set; }
        public string[] allowed_mcc { get; set; }
        public string[] blocked_mcc { get; set; }
        public string[] allowed_countries { get; set; }
        public string[] blocked_countries { get; set; }
        public string avs_type { get; set; }
        public string[] account_tokens { get; set; }
        public string[] card_tokens { get; set; }
        public bool program_level { get; set; }
    }

    public class CreateAuthRuleRequest
    {
        public List<string> AllowedMcc { get; set; }
        public List<string> BlockedMcc { get; set; }
        public List<string> AllowedCountries { get; set; }
        public List<string> BlockedCountries { get; set; }
        public string AvsType { get; set; }
        public List<string> AccountTokens { get; set; }
        public List<string> CardTokens { get; set; }
        public bool ProgramLevel { get; set; }
    }
}