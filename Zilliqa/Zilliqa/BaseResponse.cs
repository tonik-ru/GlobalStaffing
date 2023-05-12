using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Zilliqa
{
    public class BaseResponse<T>
    {
        public string id { get; set; } = "1";
        public string jsonrpc { get; set; } = "2.0";
        public ErrorResult error { get; set; }
        public T result { get; set; }
    }

    public class ErrorResult
    {
        public int code { get; set; }
        public object data { get; set; }
        public string message { get; set; }
    }
}
