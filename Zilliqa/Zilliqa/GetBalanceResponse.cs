using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Zilliqa
{
    public class GetBalanceResponse : BaseResponse<AccountBalanceResult>
    {
    }

    public class AccountBalanceResult
    {
        public BigInteger balance { get; set; }
        public int nonce { get; set; }
    }
}
