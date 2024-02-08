using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.ViaBtc
{
    public class CreateWatcherResponse : BaseResponse
    {
        public WatcherData data { get; set; }
    }

    public class WatcherData
    {
        public string access_key { get; set; }
        public string default_coin { get; set; }
        public bool global { get; set; }
        public int id { get; set; }
        public string name { get; set; }
        public string[] open_auth { get; set; }
        public string[] open_coins { get; set; }
        public string remark { get; set; }
        public string url { get; set; }
        public int user_id { get; set; }
    }
}
