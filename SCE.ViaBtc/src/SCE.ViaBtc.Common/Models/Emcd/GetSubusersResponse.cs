using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Emcd
{
    public class GetSubusersResponse : BaseResponse
    {
        public SubuserItem parent { get; set; }
        public List<SubuserItem> subusers { get; set; }
    }

    public class SubuserItem
    {
        public string id { get; set; }
        public string username { get; set; }
        public int old_id { get; set; }
    }

}
