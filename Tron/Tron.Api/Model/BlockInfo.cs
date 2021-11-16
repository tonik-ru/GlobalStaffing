using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Api.Model
{

    public class BlockInfo
    {
        public string blockID { get; set; }
        public BlockHeader block_header { get; set; }
        public Transaction2[] transactions { get; set; }
    }

    public class BlockInfoWithoutTransactions
    {
        public string blockID { get; set; }
        public BlockHeader block_header { get; set; }
    }

    public class Raw_Data
    {
        public int number { get; set; }
        public string txTrieRoot { get; set; }
        public string witness_address { get; set; }
        public string parentHash { get; set; }
        public int version { get; set; }
        public long timestamp { get; set; }
    }

    public class Transaction2
    {
        public Ret[] ret { get; set; }
        public string[] signature { get; set; }
        public string txID { get; set; }
        public ContractRawData raw_data { get; set; }
        public string raw_data_hex { get; set; }
    }

    public class Ret
    {
        public string contractRet { get; set; }
    }
}