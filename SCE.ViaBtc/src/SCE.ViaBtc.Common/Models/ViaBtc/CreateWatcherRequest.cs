using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.ViaBtc
{
    public class CreateWatcherRequest
    {
        public bool global { get; set; }
        public int user_id { get; set; }
        public string remark { get; set; }
        public string[] open_auth { get; set; }
        public string verify_type { get; set; }
        public string verify_code { get; set; }
    }
}