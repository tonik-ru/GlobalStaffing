using GlobalStaffing;
using System;
using System.Collections.Generic;

namespace PoolWithdrawal.Model
{
    public class GetPoolWithdrawalResponse
    {
        public List<PoolWithdrawalData> Pools { get; set; }
    }

    public class PoolWithdrawalData
    {
        public eNFTHarvestDataType PoolType { get; set; }
        public List<PoolWithdrawalItem> WithdrawalItems { get; set; }
    }

    public class PoolWithdrawalItem 
    {
        public string Coin { get; set; } = "";
        public DateTime Date { get; set; } 
        public decimal Amount { get; set; }
        public string ToAddress { get; set; } = "";
        public string FromAddress { get; set; } = "";
        public string TxId { get; set; } = "";
        public long Confirmations { get; set; }
        public string Status { get; set; }
        public eNFTHarvestDataType PoolType { get; set; }
        public decimal MinerShare { get; set; }
    }
}