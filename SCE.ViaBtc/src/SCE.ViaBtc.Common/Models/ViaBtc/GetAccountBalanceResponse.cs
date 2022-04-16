using System.Collections.Generic;

namespace SCE.ViaBtc.Common.Models.ViaBtc
{
    public class GetAccountBalanceResponse : BaseResponse
    {
        public List<Coin> Data { get; set; }
    }

    public class Coin
    {
        public string account_balance { get; set; }
        public string coin { get; set; }
        public string currency_mark { get; set; }
        public string freezed_balance { get; set; }
        public string freezed_profit { get; set; }
        public string value { get; set; }
    }
}
