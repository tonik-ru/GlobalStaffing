using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PlaidApiClient.Models
{
    public class Balances
    {
        public double available { get; set; }
        public double current { get; set; }
        public string iso_currency_code { get; set; }
        public double limit { get; set; }
        public object unofficial_currency_code { get; set; }
    }

    public class Account
    {
        public string account_id { get; set; }
        public Balances balances { get; set; }
        public string mask { get; set; }
        public string name { get; set; }
        public string official_name { get; set; }
        public string subtype { get; set; }
        public string type { get; set; }
    }

    public class Item
    {
        public List<string> available_products { get; set; }
        public List<string> billed_products { get; set; }
        public object error { get; set; }
        public string institution_id { get; set; }
        public string item_id { get; set; }
        public string webhook { get; set; }
    }

    public class ListAccountsResponse
    {
        public List<Account> accounts { get; set; }
        public Item item { get; set; }
        public string request_id { get; set; }
    }
}
