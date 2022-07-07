using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.ViaBtc
{
    public class GetAccountWithdrawalSettingsResponse : BaseResponse
    {
        public List<AccountWithdrawalSettings> data { get; set; }
    }

    public class AccountWithdrawalSettings
    {
        public string address { get; set; }
        public string address_type { get; set; }
        public bool can_payment { get; set; }
        public string coin { get; set; }
        public bool is_auto_pay { get; set; }
        public string min_minimal_payment { get; set; }
        public string minimal_payment { get; set; }
        public List<string> minimal_payment_choices { get; set; }
    }
}
