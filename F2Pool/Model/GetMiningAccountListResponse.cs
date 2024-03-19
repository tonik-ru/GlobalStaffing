using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool.Model
{
    public class GetMiningAccountListResponse : BaseResponse
    {
        public List<MiningUserInfo> mining_user_list { get; set; }
    }
}
