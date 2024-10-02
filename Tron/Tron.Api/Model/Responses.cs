using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Api.Model
{

    public class Account
    {
        public string address { get; set; }
        public long balance { get; set; }
        public long create_time { get; set; }
        public long latest_opration_time { get; set; }
        public ulong free_net_usage { get; set; }
        public long latest_consume_free_time { get; set; }
        public AccountResource account_resource { get; set; }
        public OwnerPermission owner_permission { get; set; }
        public ActivePermission[] active_permission { get; set; }
    }

    public class AccountResource
    {
        public long latest_consume_time_for_energy { get; set; }
    }

    public class OwnerPermission
    {
        public string permission_name { get; set; }
        public int threshold { get; set; }
        public Key[] keys { get; set; }
    }

    public class Key
    {
        public string address { get; set; }
        public int weight { get; set; }
    }

    public class ActivePermission
    {
        public string type { get; set; }
        public int id { get; set; }
        public string permission_name { get; set; }
        public int threshold { get; set; }
        public string operations { get; set; }
        public Key[] keys { get; set; }
    }


    public class Block
    {
        public string blockID { get; set; }
        public BlockHeader block_header { get; set; }
    }

    public class BlockHeader
    {
        public RawData raw_data { get; set; }
        public string witness_signature { get; set; }
    }

    public class RawData
    {
        public ulong number { get; set; }
        public string txTrieRoot { get; set; }
        public string witness_address { get; set; }
        public string parentHash { get; set; }
        public int version { get; set; }
        [JsonConverter(typeof(MillisecondsEpochConverter))]
        public DateTime timestamp { get; set; }
    }

    public class TriggerConstantContractResult
    {
        public string[] constant_result { get; set; }
        public ResultStatus result { get; set; }
        public ulong energy_penalty { get; set; }
        public ulong energy_used { get; set; }
    }

    public class ResultStatus
    {
        public bool result { get; set; }
        public string code { get; set; }
        public string message { get; set; }
    }


    public class TriggerContractResult
    {
        public ResultStatus result { get; set; }
        public Transaction transaction { get; set; }
    }

    public class Transaction
    {
        public bool visible { get; set; }
        public string txID { get; set; }
        public object raw_data { get; set; }
        public string raw_data_hex { get; set; }
    }

    public class ContractRawData
    {
        public Contract[] contract { get; set; }
        public string ref_block_bytes { get; set; }
        public string ref_block_hash { get; set; }
        //[JsonConverter(typeof(MillisecondsEpochConverter))]
        //public DateTime expiration { get; set; }
        //[JsonConverter(typeof(MillisecondsEpochConverter))]
        //public DateTime timestamp { get; set; }
    }

    public class Contract
    {
        public ContractParameter parameter { get; set; }
        public string type { get; set; }
    }

    public class ContractParameter
    {
        public Value value { get; set; }
        public string type_url { get; set; }
    }

    public class Value
    {
        public string data { get; set; }
        public string owner_address { get; set; }
        public string contract_address { get; set; }
        public long amount { get; set; }
        public string to_address { get; set; }
    }

    public class BroadcastTransactionResult
    {
        public bool result { get; set; }
        public string txid { get; set; }
        public string code { get; set; }
        public string message { get; set; }
    }

    public class TransactionInfo
    {
        public string id { get; set; }
        public ulong fee { get; set; }
        public ulong blockNumber { get; set; }
        [JsonConverter(typeof(MillisecondsEpochConverter))]
        public DateTime blockTimeStamp { get; set; }
        public string[] contractResult { get; set; }
        public string contract_address { get; set; }
        public Receipt receipt { get; set; }
        public Log[] log { get; set; }
        public string result { get; set; }
    }

    public class Receipt
    {
        public ulong energy_fee { get; set; }
        public ulong energy_usage_total { get; set; }
        public ulong net_usage { get; set; }
        public string result { get; set; }
    }

    public class Log
    {
        public string address { get; set; }
        public string[] topics { get; set; }
        public string data { get; set; }
    }

    public class GetTransactionInfoByBlockNumResult : List<TransactionInfo>
    {
    }
}
