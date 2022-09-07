using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicApi.Model
{
    public class ListTransactionsReponse : PagedResponse<Transaction>
    {
    }

    public class Transaction
    {
        public int amount { get; set; }
        public CardInfo card { get; set; }
        public DateTime created { get; set; }
        public List<Event> events { get; set; }
        public List<Funding> Funding { get; set; }
        public Merchant merchant { get; set; }
        public string result { get; set; }
        public int settled_amount { get; set; }
        public string status { get; set; }
        public string token { get; set; }
    }

    public class Merchant
    {
        public string acceptor_id { get; set; }
        public string city { get; set; }
        public string country { get; set; }
        public string descriptor { get; set; }
        public string mcc { get; set; }
        public string state { get; set; }
    }

    public class Event
    {
        public int amount { get; set; }
        public DateTime created { get; set; }
        public string result { get; set; }
        public string token { get; set; }
        public string type { get; set; }
    }

    public class Funding
    {
        public int amount { get; set; }
        public string token { get; set; }
        public string type { get; set; }
    }
}
