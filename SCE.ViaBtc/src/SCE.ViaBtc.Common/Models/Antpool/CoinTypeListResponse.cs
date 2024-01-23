using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Antpool
{
    public class CoinTypeListResponse : BaseResponse<ItemsDataResponse<CoinTypeItem>>
    {
    }

    public class CoinTypeItem
    {
        public string coinName { get; set; }
        public string coinType { get; set; }
    }
}
