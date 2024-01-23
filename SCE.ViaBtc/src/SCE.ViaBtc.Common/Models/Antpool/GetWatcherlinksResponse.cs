using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Antpool
{
    public class GetWatcherlinksResponse : BaseResponse<PagedDataResponse<WatcherItem>>
    {
    }

    public class WatcherItem
    {
        public int id { get; set; }
        public string userId { get; set; }
        public string accessKey { get; set; }
        public string remark { get; set; }
        public long createTime { get; set; }
        public string permissions { get; set; }
        public string coinType { get; set; }
    }
}
