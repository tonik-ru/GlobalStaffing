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
        public ulong BlockNum { get; set; }
        public string FromAddress { get; set; }
        public string ToAddress { get; set; }
        public long Amount { get; set; }
        public string ContractAddress { get; set; }
        public DateTime Timestamp { get; set; }
        public ulong Fee { get; set; }
        public string ContractResult { get; set; }
        public long Confirmations { get; set; }
    }

    public class TransactionLogs
    {
        public DateTime BlockDate { get; set; }
        public List<TxLogInfo> TxLogs { get; set; }
    }
}
