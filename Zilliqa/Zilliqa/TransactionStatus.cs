using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Zilliqa
{
    public class GetTransactionStatusResponse : BaseResponse<GetTransactionStatusResult>
    {
    }

    public class GetTransactionStatusResult
    {
        public string ID { get; set; }
        public _Id _id { get; set; }
        public BigInteger amount { get; set; }
        public string data { get; set; }
        public string epochInserted { get; set; }
        public string epochUpdated { get; set; }
        public string gasLimit { get; set; }
        public string gasPrice { get; set; }
        [JsonConverter(typeof(MicrosecondsEpochConverter))]
        public string lastModified { get; set; }
        public int modificationState { get; set; }
        public string nonce { get; set; }
        public string senderAddr { get; set; }
        public string signature { get; set; }
        public int status { get; set; }
        public bool success { get; set; }
        public string toAddr { get; set; }
        public string version { get; set; }
    }

    public class _Id
    {
        public string oid { get; set; }
    }
}