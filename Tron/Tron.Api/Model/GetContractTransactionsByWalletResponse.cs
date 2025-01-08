using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Api.Model
{
    public class GetContractTransactionsByWalletResponse
    {
        public DatumCTrx[] data { get; set; }
        public bool success { get; set; }
        public MetaCTrx meta { get; set; }
        public string error { get; set; }
    }

    public class MetaCTrx
    {
        public long at { get; set; }
        public string fingerprint { get; set; }
        public LinksCTrx links { get; set; }
        public int page_size { get; set; }
    }

    public class LinksCTrx
    {
        public string next { get; set; }
    }

    public class DatumCTrx
    {
        public string transaction_id { get; set; }
        public Token_InfoCrtx token_info { get; set; }
        [JsonConverter(typeof(MillisecondsEpochConverter))]
        public DateTime block_timestamp { get; set; }
        public string from { get; set; }
        public string to { get; set; }
        public string type { get; set; }
        public string value { get; set; }
    }

    public class Token_InfoCrtx
    {
        public string symbol { get; set; }
        public string address { get; set; }
        public int decimals { get; set; }
        public string name { get; set; }
    }

}
