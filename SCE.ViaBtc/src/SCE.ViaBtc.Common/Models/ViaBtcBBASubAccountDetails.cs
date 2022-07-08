using System;

namespace SCE.ViaBtc.Common.Models
{
    public class ViaBtcBBASubAccountDetails
    {
        public int NftId { get; set; }
        public int ViaBtcId { get; set; }
        public decimal? NftPendingBalance { get; set; }
        public string NftWallet { get; set; }
        public string NftWithdrawalSetting { get; set; }
        public string AccountName { get; set; }
        public string BtcWithdrawalWallet { get; set; }
        public string BtcWithdrawalSetting { get; set; }
        public DateTime LastWithdrawalDate { get; set; }
        public string LastWithdrawalAmount { get; set; }
    }
}
