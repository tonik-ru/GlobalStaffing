using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Zilliqa
{
    public class GetTransactionDetailsResponse : BaseGraphQLResponse<GetTransactionDetailsRoot>
    {
    }

    public class GetTransactionDetailsRoot
    {
        public GetTransactionDetailsResult getTransactionDetails { get; set; }
    }

    public class GetTransactionDetailsResult
    {
        public List<GetTransactionDetailsItem> list { get; set; }
    }

    public class GetTransactionDetailsItem
    {
        public string blockID { get; set; }
        public string TxId { get; set; }
        public string toAddress { get; set; }
        public string fromAddress { get; set; }
        public string tokenAddress { get; set; }
        public string amount { get; set; }
        public string gasAmount { get; set; }
        public string gasPrice { get; set; }
        [JsonConverter(typeof(MicrosecondsEpochConverter))]
        public DateTime timestamp { get; set; }
    }
}
