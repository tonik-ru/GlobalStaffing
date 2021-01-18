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
        public object CustomId { get; set; }
        public double? ExchangeRate { get; set; }
        [JsonConverter(typeof(EpochTimeConverter))]
        public DateTime CreatedAt { get; set; }
        public Fees Fees { get; set; }
        public decimal TotalFees { get; set; }
        [JsonConverter(typeof(EpochTimeConverter))]
        public DateTime? CompletedAt { get; set; }
        public object CancelledAt { get; set; }
        public object FailureReason { get; set; }
        [JsonConverter(typeof(EpochTimeConverter))]
        public DateTime? ExpiresAt { get; set; }
        public object ReversingSubStatus { get; set; }
        public object ReversalReason { get; set; }
        public object PendingSubStatus { get; set; }
        public string Dest { get; set; }
        public object BlockchainTx { get; set; }
        public List<StatusHistory> StatusHistories { get; set; }
        public string Owner { get; set; }
        public string Source { get; set; }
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

}