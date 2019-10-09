using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PlaidApiClient.Models
{
    public class ListTransactionsRequest : TokenizedRequest
    {
        [JsonConverter(typeof(DateOnlyDateTimeConverter))]
        public DateTime start_date { get; set; }
        [JsonConverter(typeof(DateOnlyDateTimeConverter))]
        public DateTime end_date { get; set; }
        public ListTransactionsRequestOptions options { get; set; }

    }

    public class ListTransactionsRequestOptions
    {
        public List<string> account_ids { get; set; }
        public int count { get; set; }
        public int offset { get; set; }
    }
}