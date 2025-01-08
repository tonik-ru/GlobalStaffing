using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Api.Model
{
    public class GetTransactionsByWalletResponse
    {
        public ExtendedTransaction2[] data { get; set; }
        public bool success { get; set; }
        public Meta meta { get; set; }
        public string error { get; set; }
    }

    public class ExtendedTransaction2: Transaction2
    {
        public ulong blockNumber { get; set; }
        [JsonConverter(typeof(MillisecondsEpochConverter))]
        public DateTime block_timestamp { get; set; }
    }

    public class Meta
    {
        public long at { get; set; }
        public string fingerprint { get; set; }
        public Links links { get; set; }
        public int page_size { get; set; }
    }

    public class Links
    {
        public string next { get; set; }
    }
}
