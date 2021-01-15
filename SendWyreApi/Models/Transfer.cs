using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SendWyreApi.Models
{
    public class Transfer
    {
        public string owner { get; set; }
        public string source { get; set; }
        public long? createdAt { get; set; }
        public decimal? sourceAmount { get; set; }
        public string destCurrency { get; set; }
        public string sourceCurrency { get; set; }
        public string customId { get; set; }
        public long? completedAt { get; set; }
        public long? cancelledAt { get; set; }
        public string failureReason { get; set; }
        public long? expiresAt { get; set; }
        public long? updatedAt { get; set; }
        public string status { get; set; }
        public decimal? exchangeRate { get; set; }
        public decimal? destAmount { get; set; }
        public Dictionary<string,decimal> fees { get; set; }
        public decimal? totalFees { get; set; }
        public BlockchainTx blockchainTx { get; set; }
        public string reversalReason { get; set; }
        public string reversingSubStatus { get; set; }
        public string dest { get; set; }
        public List<StatusHistory> statusHistories { get; set; }
        public string pendingSubStatus { get; set; }
        public string message { get; set; }
        public string id { get; set; }
        public decimal? USDFeeDebit { get; set; }
        public decimal? USDTDebit { get; set; }
        public decimal? USDTFeeDebit { get; set; }
        public decimal? USDTCredit { get; set; }
        public decimal? USDCDebit { get; set; }
        public decimal? USDCFeeDebit { get; set; }
        public decimal? USDCCredit { get; set; }
        public string blockchainTxId { get; set; }
        public long? closedAt { get; set; }
        public string destName { get; set; }
        public string destNickname { get; set; }
        public string sourceName { get; set; }
        public string type { get; set; }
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

    public class StatusHistory
    {
        public string id { get; set; }
        public string transferId { get; set; }
        public long? createdAt { get; set; }
        public string type { get; set; }
        public int? statusOrder { get; set; }
        public string statusDetail { get; set; }
        public string state { get; set; }
        public string failedState { get; set; }
    }
}

