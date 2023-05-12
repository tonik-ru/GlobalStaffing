using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Zilliqa
{
    public class GetBlockTransactionsResponse : BaseResponse<GetBlockTransactionsResult>
    {
    }

    public class GetBlockTransactionsResult : List<Transaction>
    {
    }

    //public class BlockTransactions
    //{
    //    public int CurrPage { get; set; }
    //    public int NumPages { get; set; }
    //    public Transaction[] Transactions { get; set; }
    //}

    public class Transaction
    {
        public string ID { get; set; }
        public BigInteger amount { get; set; }
        public BigInteger gasLimit { get; set; }
        public BigInteger gasPrice { get; set; }
        public BigInteger nonce { get; set; }
        public Receipt receipt { get; set; }
        public string senderPubKey { get; set; }
        public string signature { get; set; }
        public string toAddr { get; set; }
        public string version { get; set; }
    }

    public class Receipt
    {
        public BigInteger cumulative_gas { get; set; }
        public BigInteger epoch_num { get; set; }
        public bool success { get; set; }
    }
}
