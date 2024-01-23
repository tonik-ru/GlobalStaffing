using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Antpool
{
    public class EmailValidateResponse:BaseResponse<EmailValidateData>
    {
    }

    public class EmailValidateData
    {
        public string coinType { get; set; }
        public string userId { get; set; }
        public string changeType { get; set; }
    }
}
