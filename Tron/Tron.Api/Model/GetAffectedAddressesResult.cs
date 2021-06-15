using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Api.Model
{
    public class GetTransactionsResult
    {
        public int BlockHeight { get; set; }
        public List<TxLogInfo> Transactions { get; set; }
    }
}
