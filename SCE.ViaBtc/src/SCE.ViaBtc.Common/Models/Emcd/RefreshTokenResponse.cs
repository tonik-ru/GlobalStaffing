using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Emcd
{
    public class RefreshTokenResponse : BaseResponse
    {
        public string access_token { get; set; }
        public string refresh_token { get; set; }
    }
}
