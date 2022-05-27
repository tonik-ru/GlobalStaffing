using System.Collections.Generic;

namespace SCE.ViaBtc.Common.Models.ViaBtc
{
    public class GetAccountUsersResponse : BaseResponse
    {
        public Pagnation data { get; set; }
    }

    public class Pagnation
    {
        public int count { get; set; }
        public int curr_page { get; set; }
        public List<AccountInfo> data { get; set; }
        public bool has_next { get; set; }
        public int total { get; set; }
        public int total_page { get; set; }
    }
}
