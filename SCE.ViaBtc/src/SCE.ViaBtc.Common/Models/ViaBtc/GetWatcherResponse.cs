using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.ViaBtc
{
    public class GetWatcherResponse : BaseResponse
    {
        public PagedWatcherData data { get; set; }

    }

    public class PagedWatcherData
    {
        public int count { get; set; }
        public int curr_page { get; set; }
        public List<WatcherData> data { get; set; }
        public bool has_next { get; set; }
        public int total { get; set; }
        public int total_page { get; set; }
    }
}
