using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Antpool
{
    public class GetAccountWithdrawalSettingsResponse: BaseResponse<ItemsDataResponse<AccountWithdrawalSettingsItem>>
    {
    }

    public class AccountWithdrawalSettingsItem
    {
        public string userId { get; set; }
        public string coinType { get; set; }
        public decimal? miniPayment { get; set; }
        public string payMethod { get; set; }
        public string wallet { get; set; }
        public string miningCoin { get; set; }
        public string paymentId { get; set; }
        public string isLocked { get; set; }
        public decimal? miniPaymentSystem { get; set; }
        public List<string> payMethodList { get; set; }
    }
}
