using System.Collections.Generic;

namespace SCE.ViaBtc.Common.Models.ViaBtc
{
    public class GetAccountWithdrawalHistoryResponse : BaseResponse
    {
        public GetAccountWithdrawalHistoryPagnation data { get; set; }
    }

    public class GetAccountWithdrawalHistoryPagnation
    {
        public int count { get; set; }
        public int curr_page { get; set; }
        public List<AccountWithdrawalHistory> data { get; set; }
        public bool has_next { get; set; }
        public int total { get; set; }
        public int total_page { get; set; }
    }

    public class AccountWithdrawalHistory
    {
        public string address { get; set; }
        public string address_url { get; set; }
        public string amount { get; set; }
        public string business { get; set; }
        public string coin { get; set; }
        public int confirmations { get; set; }
        public object external_system { get; set; }
        public int id { get; set; }
        public bool is_inner { get; set; }
        public int need_confirmations { get; set; }
        public string status { get; set; }
        public long time { get; set; }
        public string tx { get; set; }
        public string tx_fee { get; set; }
        public string tx_url { get; set; }
    }
}
