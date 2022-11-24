using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public class TransferRequest
    {
        public string Source { get; set; }
        public string SourceCurrency { get; set; }
        public string SourceAmount { get; set; }
        public object Dest { get; set; }
        public string DestCurrency { get; set; }
        public string DestAmount { get; set; }
        public string Message { get; set; }
        public bool AutoConfirm { get; set; }
        public bool Preview { get; set; }
        public bool AmountIncludesFees { get; set; }
        public string CustomId { get; set; }
    }

    public class TransferResponse
    {
        public string Id { get; set; }
        public decimal SourceAmount { get; set; }
        public string SourceCurrency { get; set; }
        public decimal DestAmount { get; set; }
        public string DestCurrency { get; set; }
        public string Status { get; set; }
        public string Message { get; set; }
        public string CustomId { get; set; }
        public double? ExchangeRate { get; set; }
        [JsonConverter(typeof(EpochTimeConverter))]
        public DateTime CreatedAt { get; set; }
        public Fees Fees { get; set; }
        public decimal TotalFees { get; set; }
        [JsonConverter(typeof(EpochTimeConverter))]
        public DateTime? CompletedAt { get; set; }
        [JsonConverter(typeof(EpochTimeConverter))]
        public DateTime? CancelledAt { get; set; }
        public object FailureReason { get; set; }
        [JsonConverter(typeof(EpochTimeConverter))]
        public DateTime? ExpiresAt { get; set; }
        public object ReversingSubStatus { get; set; }
        public object ReversalReason { get; set; }
        public object PendingSubStatus { get; set; }
        public string Dest { get; set; }
        public List<StatusHistory> StatusHistories { get; set; }
        public string Owner { get; set; }
        public string Source { get; set; }
        [JsonConverter(typeof(EpochTimeConverter))]
        public DateTime? UpdatedAt { get; set; }
        public BlockchainTx BlockchainTx { get; set; }
        public decimal USDFeeDebit { get; set; }
        public decimal USDTDebit { get; set; }
        public decimal USDTFeeDebit { get; set; }
        public decimal USDTCredit { get; set; }
        public decimal USDCDebit { get; set; }
        public decimal USDCFeeDebit { get; set; }
        public decimal USDCCredit { get; set; }
        public decimal BTCCredit { get; set; }
        public decimal BTCDebit { get; set; }
        public decimal BTCFeeDebit { get; set; }
        public string BlockchainTxId { get; set; }
        [JsonConverter(typeof(EpochTimeConverter))]
        public DateTime? ClosedAt { get; set; }
        public string DestName { get; set; }
        public string DestNickname { get; set; }
        public string SourceName { get; set; }
        public string Type { get; set; }
        public bool Send { get; set; }
    }

    public class Fees : Dictionary<string, decimal>
    {

    }

    public class StatusHistory
    {
        public string Id { get; set; }
        public string TransferId { get; set; }
        public object CreatedAt { get; set; }
        public string Type { get; set; }
        public int StatusOrder { get; set; }
        public string StatusDetail { get; set; }
        public string State { get; set; }
        public object FailedState { get; set; }
    }

    public class BlockchainTx
    {
        public string id { get; set; }
        public string networkTxId { get; set; }
        public long? createdAt { get; set; }
        public int? confirmations { get; set; }
        public long? timeObserved { get; set; }
        public long? blockTime { get; set; }
        public string blockhash { get; set; }
        public decimal? amount { get; set; }
        public string direction { get; set; }
        public decimal? networkFee { get; set; }
        public string address { get; set; }
        public string sourceAddress { get; set; }
        public string currency { get; set; }
        public string twinTxId { get; set; }
    }
}