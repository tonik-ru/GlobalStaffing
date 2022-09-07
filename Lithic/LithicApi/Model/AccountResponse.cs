using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicApi.Model
{ 
    public class AccountResponse : PagedResponse<AccountInfo>
    {
    }
    
    public class AccountInfo
    {
        public string Token { get; set; }
        public AccountState State { get; set; }
        public SpendLimit SpendLimit { get; set; }
        public List<string> AuthRuleTokens { get; set; }
        public object VerificationAddress { get; set; }
        public AccountHolder AccountHolder { get; set; }
    }

    public class SpendLimit
    {
        public int? Daily { get; set; }
        public int? Monthly { get; set; }
        public int? Lifetime { get; set; }
    }

    public class AccountHolder
    {
        public string Token { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
    }
}