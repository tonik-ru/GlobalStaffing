using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace CoinChangeApi.Model
{
    public class TransactionListPage
    {
        public string next { get; set; }
        public string previous { get; set; }
        public int count { get; set; }
        public List<Transaction> results { get; set; }
    }
}