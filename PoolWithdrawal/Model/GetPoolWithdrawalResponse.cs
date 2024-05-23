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
        public Dictionary<string, List<PoolWithdrawalItem>> WithdrawalItems { get; set; }
    }

    public class PoolWithdrawalItem 
    {
        public string Coin { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string Address { get; set; }
        public string TxId { get; set; }
    }
}