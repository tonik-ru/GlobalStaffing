using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Zilliqa
{
    public class BaseRequest
    {
        public string id { get; set; } = "1";
        public string jsonrpc { get; set; } = "2.0";
        public string method { get; set; }
        public object @params { get; set; }
    }
}
