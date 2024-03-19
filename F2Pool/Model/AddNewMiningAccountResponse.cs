using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Cache;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool.Model
{
    public class MiningUserInfo : BaseResponse
    {
        public string mining_user_name { get; set; }
        public List<ReadOnlyPage> pages { get; set; }
        public List<Wallet> wallets { get; set; }
        public string description { get; set; }
    }

    public class Wallet
    {
        public string currency { get; set; }
        public string address { get; set; }
        public string threshold { get; set; }
        public string result { get; set; }
    }

    public class ReadOnlyPage
    {
        public string key { get; set; }
        public string permissions { get; set; }
        public string page_name { get; set; }
    }
}
