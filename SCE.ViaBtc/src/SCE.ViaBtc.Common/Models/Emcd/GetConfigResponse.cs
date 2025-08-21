using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Models.Emcd
{
    public class GetConfigResponse : BaseResponse
    {
        public Coin[] coins { get; set; }
        public int total_count { get; set; }
    }

    public class Coin
    {
        public string id { get; set; }
        public string title { get; set; }
        public string description { get; set; }
        public string media_url { get; set; }
        public Network[] networks { get; set; }
        public int legacy_coin_id { get; set; }
        public int sort_priority_wallet { get; set; }
        public int sort_priority_mining { get; set; }
        public bool is_active { get; set; }
        public bool is_withdrawals_disabled { get; set; }
        public string mining_reward_type { get; set; }
        public bool is_exchange { get; set; }
        public bool is_converter { get; set; }
    }

    public class Network
    {
        public string coin_id { get; set; }
        public string network_id { get; set; }
        public string title { get; set; }
        public string description { get; set; }
        public string contract_address { get; set; }
        public string explorer_url { get; set; }
        public decimal minpay_mining { get; set; }
        public decimal withdrawal_fee { get; set; }
        public decimal withdrawal_min_limit { get; set; }
        public int decimals { get; set; }
        public int hash_divisor_power_of_ten { get; set; }
        public int withdrawal_fee_ttl_seconds { get; set; }
        public bool is_active { get; set; }
        public bool is_mining { get; set; }
        public bool is_wallet { get; set; }
        public bool is_free_withdraw { get; set; }
        public bool is_withdrawals_disabled { get; set; }
        public int priority { get; set; }
    }

}
