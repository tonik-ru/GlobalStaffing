using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitcoreClient.Model
{
    public partial class TrasactionDetails
    {
        public string Id { get; set; }
        public string Txid { get; set; }
        public string Network { get; set; }
        public string Chain { get; set; }
        public long BlockHeight { get; set; }
        public string BlockHash { get; set; }
        public string BlockTime { get; set; }
        public string BlockTimeNormalized { get; set; }
        public bool Coinbase { get; set; }
        public long Locktime { get; set; }
        public long InputCount { get; set; }
        public long OutputCount { get; set; }
        public long Size { get; set; }
        public long Fee { get; set; }
        public long Value { get; set; }
        public long Confirmations { get; set; }
        public Coins Coins { get; set; }
    }

    public class Coins
    {
        public List<Coin> Inputs { get; set; }
        public List<Coin> Outputs { get; set; }
    }

    public class Coin
    {
        public string Id { get; set; }
        public string Chain { get; set; }
        public string Network { get; set; }
        public bool Coinbase { get; set; }
        public long MintIndex { get; set; }
        public string SpentTxid { get; set; }
        public string MintTxid { get; set; }
        public long MintHeight { get; set; }
        public long SpentHeight { get; set; }
        public string Address { get; set; }
        public string Script { get; set; }
        public long Value { get; set; }
        public long Confirmations { get; set; }
    }


    public class FeeLevel
    {
        public string Level { get; set; }
        public long FeePerKb { get; set; }
        public long NbBlocks { get; set; }
    }

    public class BroadcastTx
    {
        public string rawTx { get; set; }
    }

    public class FeeEstimation
    {
        public int Blocks { get; set; }
        public double Feerate { get; set; }
    }

    public class AddressBalance
    {
        public long Confirmed { get; set; }
        public long Unconfirmed { get; set; }
        public long Balance { get; set; }
    }

    public class ErrorResponse
    {
        public string message { get; set; }
    }
}