using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Antpool
{
    public class MergeAddressRequest
    {
        public string coinType { get; set; }
        public string wallet { get; set; }
        public string userId { get; set; }
        public string mergeCoin { get; set; }
    }
}
