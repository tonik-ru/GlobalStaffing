using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Antpool
{
    public class GetUserInfoResponse : BaseResponse<UserInfoData>
    {
    }

    public class UserInfoData
    {
        public bool? authorizedUser { get; set; }
        public string coinType { get; set; }
        public string userId { get; set; }
        public string email { get; set; }
    }
}
