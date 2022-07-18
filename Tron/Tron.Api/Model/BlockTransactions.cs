using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Api.Model
{
    public class BlockTransactions
    {
        public ulong BlockHeight { get; set; }
        public DateTime Timestamp { get; set; }
        public List<TxLogInfo> Transactions { get; set; }
    }
}
