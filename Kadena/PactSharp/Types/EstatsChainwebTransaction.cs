using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PactSharp.Types
{
    public class EstatsChainwebTransaction
    {
        public string amount { get; set; }
        public string blockHash { get; set; }
        public DateTime blockTime { get; set; }
        public int chain { get; set; }
        public object crossChainAccount { get; set; }
        public object crossChainId { get; set; }
        public string fromAccount { get; set; }
        public int height { get; set; }
        public int idx { get; set; }
        public string requestKey { get; set; }
        public string toAccount { get; set; }
        public string token { get; set; }
    }
}
