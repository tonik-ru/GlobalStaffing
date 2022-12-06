using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Api.Model
{
    public class ChainParams
    {
        public List<ChainParam> ChainParameter { get; set; }
    }

    public class ChainParam
    {
        public string Key { get; set; }
        public decimal Value { get; set; }
    }
}
