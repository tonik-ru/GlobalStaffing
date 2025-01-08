using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Api.Model
{
    public class GetContractInfoResponse
    {
        public Smart_Contract smart_contract { get; set; }
    }

    public class Smart_Contract
    {
        public string bytecode { get; set; }
        public string name { get; set; }
        public string origin_address { get; set; }
        public string contract_address { get; set; }
        public string code_hash { get; set; }
    }
}
