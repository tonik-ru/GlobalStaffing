using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Net.Common
{
    public class AbiParam
    {
        public AbiParam(string type, object value)
        {
            this.Type = type;
            this.Value = value;
        }
        public string Type { get; set; }
        public object Value { get; set; }
    }
}
