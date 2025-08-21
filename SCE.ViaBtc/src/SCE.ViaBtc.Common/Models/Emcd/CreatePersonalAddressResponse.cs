using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Emcd
{
    public class CreatePersonalAddressResponse : BaseResponse
    {
        public string secret_key { get; set; }
        public string[] required { get; set; }
        public int current_two_fa_code_len { get; set; }
    }
}
