using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Api.Model
{
    public class CallContractRequest
    {
        public string contract_address { get; set; }
        public string owner_address { get; set; }
        public string function_selector { get; set; }
        public string parameter { get; set; }
        public int call_value { get; set; }
        public int fee_limit { get; set; }
    }
}