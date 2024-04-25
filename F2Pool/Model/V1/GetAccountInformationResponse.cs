using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool.Model.V1
{ 
    public class GetAccountInformationResponse: BaseV1Response
    {
        public decimal balance { get; set; }
        public decimal delay_hashes_last_day { get; set; }
        public decimal fixed_balance { get; set; }
        public decimal fixed_value { get; set; }
        public decimal hashes_last_day { get; set; }
        public decimal hashes_last_hour { get; set; }
        public decimal hashrate { get; set; }
        //public Last last { get; set; }
        public decimal local_hash { get; set; }
        public decimal local_hashes_last_day { get; set; }
        public System.Numerics.BigInteger ori_hashes_last_day { get; set; }
        public decimal ori_hashrate { get; set; }
        public decimal ori_value_last_day { get; set; }
        public decimal paid { get; set; }
        public string paid_date { get; set; }
        public decimal paid_state { get; set; }
        public object[] payout_history { get; set; }
        public object[] payout_history_fee { get; set; }
        public decimal stale_hashes_rejected_last_day { get; set; }
        public decimal stale_hashes_rejected_last_hour { get; set; }
        public decimal static_balance { get; set; }
        public decimal static_value { get; set; }
        public decimal today_est_base { get; set; }
        public decimal today_est_tx_fee { get; set; }
        public decimal today_paid { get; set; }
        public object[] user_payout { get; set; }
        public decimal value { get; set; }
        public decimal value_change { get; set; }
        public decimal value_last_day { get; set; }
        public decimal value_today { get; set; }
        public decimal worker_length { get; set; }
        public decimal worker_length_online { get; set; }
        public object[][] workers { get; set; }
        public Dictionary<DateTime, decimal> hashrate_history { get; set; }
        public Dictionary<DateTime, decimal> hashrate_history_delay { get; set; }
        public Dictionary<DateTime, decimal> hashrate_history_stale { get; set; }
    }
}
