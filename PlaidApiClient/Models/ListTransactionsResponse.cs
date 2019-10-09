using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PlaidApiClient.Models
{
    public class ListTransactionsResponse
    {
        public List<Account> Accounts { get; set; }
        public List<Transaction> Transactions { get; set; }
        public Item Item { get; set; }
        public int TotalTransactions { get; set; }
        public string RequestId { get; set; }
    }

    public class Transaction
    {
        public string AccountId { get; set; }
        public double Amount { get; set; }
        public string IsoCurrencyCode { get; set; }
        public string UnofficialCurrencyCode { get; set; }
        public List<string> Category { get; set; }
        public int CategoryId { get; set; }
        public DateTime Date { get; set; }
        public Location Location { get; set; }
        public string Name { get; set; }
        public object PaymentMeta { get; set; }
        public bool Pending { get; set; }
        public object PendingTransactionId { get; set; }
        public object AccountOwner { get; set; }
        public string TransactionId { get; set; }
        public string TransactionType { get; set; }
    }

    public class Location
    {
        public string Address { get; set; }
        public string City { get; set; }
        public string Region { get; set; }
        public int PostalCode { get; set; }
        public string Country { get; set; }
        public double? Lat { get; set; }
        public double? Lon { get; set; }
    }
}
