using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Antpool
{
    public class CreateWatcherRequest
    {
        public string userId { get; set; }
        public string coinType { get; set; }
        public string permissions { get; set; }
        public string remark { get; set; }
    }
}
