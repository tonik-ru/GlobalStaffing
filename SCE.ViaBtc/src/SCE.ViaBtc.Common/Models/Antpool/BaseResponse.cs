using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Antpool
{
    public class BaseResponse
    {
        public int code { get; set; }
        public string msg { get; set; }
    }

    public class BaseResponse<T> : BaseResponse
    {
        public T data { get; set; }
    }
}
