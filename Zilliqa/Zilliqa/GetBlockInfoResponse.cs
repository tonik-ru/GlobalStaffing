using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Zilliqa
{
    public class GetBlockInfoResponse : BaseResponse<GetBlockInfoResult>
    {
    }

    public class GetBlockInfoResult
    {
        public BlockBody body { get; set; }
        public BlockHeader header { get; set; }
    }

    public class BlockBody
    {
        public string BlockHash { get; set; }
        public string HeaderSign { get; set; }
        public Microblockinfo[] MicroBlockInfos { get; set; }
    }

    public class Microblockinfo
    {
        public string MicroBlockHash { get; set; }
        public int MicroBlockShardId { get; set; }
        public string MicroBlockTxnRootHash { get; set; }
    }

    public class BlockHeader
    {
        public ulong BlockNum { get; set; }
        public string DSBlockNum { get; set; }
        public string GasLimit { get; set; }
        public string GasUsed { get; set; }
        public string MbInfoHash { get; set; }
        public string MinerPubKey { get; set; }
        public int NumMicroBlocks { get; set; }
        public int NumPages { get; set; }
        public int NumTxns { get; set; }
        public string PrevBlockHash { get; set; }
        public string Rewards { get; set; }
        public string StateDeltaHash { get; set; }
        public string StateRootHash { get; set; }
        [JsonConverter(typeof(MicrosecondsEpochConverter))]
        public DateTime Timestamp { get; set; }
        public string TxnFees { get; set; }
        public int Version { get; set; }
    }
}