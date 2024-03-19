using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool.Model
{
    public class ModifyWalletAddressResponse : BaseResponse
    {
        public Dictionary<string, AccountWalletData> results { get; set; }
    }

    public class AccountWalletData
    {
        public string mining_user_name { get; set; }
        public List<Wallet> wallet_result { get; set; }
    }
}
