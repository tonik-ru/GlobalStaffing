using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Zilliqa
{
    public class GetSmartContractCodeResponse : BaseResponse<GetSmartContractCode>
    {
    }

    public class GetSmartContractCode
    {
        public string code { get; set; }
    }
}
