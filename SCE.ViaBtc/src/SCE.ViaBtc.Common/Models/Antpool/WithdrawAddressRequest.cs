using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Antpool
{
    public class WithdrawAddressRequest
    {
        public string coinType { get; set; }
        public string wallet { get; set; }
        public decimal? miniPayment { get; set; }
        public string payMethod { get; set; }
        public string userId { get; set; }
    }
}
