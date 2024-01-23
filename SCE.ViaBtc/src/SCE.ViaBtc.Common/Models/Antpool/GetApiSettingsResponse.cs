using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Antpool
{
    public class GetApiSettingsResponse : BaseResponse<ItemsDataResponse<ApiSettings>>
    {
    }

    public class ApiSettings
    {
        public int id { get; set; }
        public string userId { get; set; }
        public string apiKey { get; set; }
        public string apiSecret { get; set; }
        public object ipFilters { get; set; }
        public string permissions { get; set; }
        public string type { get; set; }
        public string status { get; set; }
        public string activateFlag { get; set; }
        public DateTime createTime { get; set; }
        public object accessTime { get; set; }
        public float feeRate { get; set; }
        public string excludeFeeFlag { get; set; }
    }

}
