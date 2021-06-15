using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Api.Model
{
    public class TxLogInfo
    {
        public string TxId { get; set; }
        public int BlockNum { get; set; }
        public string FromAddress { get; set; }
        public string ToAddress { get; set; }
        public long Amount { get; set; }
        public string ContractAddress { get; set; }
    }
}
