using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Zilliqa
{
    public class GetTransactionsResponse : BaseGraphQLResponse<GetTransactionsData>
    {
    }

    public class GetTransactionsData
    {
        public Txpagination txPagination { get; set; }
    }

    public class Txpagination
    {
        public int count { get; set; }
        public List<GetTransactionsItem> items { get; set; }
        public Pageinfo pageInfo { get; set; }
    }

    public class Pageinfo
    {
        public int currentPage { get; set; }
        public int perPage { get; set; }
        public int pageCount { get; set; }
        public int itemCount { get; set; }
        public bool hasNextPage { get; set; }
        public bool hasPreviousPage { get; set; }
    }

    public class GetTransactionsItem
    {
        public string ID { get; set; }
        public string fromAddr { get; set; }
        public string toAddr { get; set; }
        public string amount { get; set; }
        [JsonConverter(typeof(MicrosecondsEpochConverter))]
        public DateTime timestamp { get; set; }
        public string type { get; set; }
    }

}
