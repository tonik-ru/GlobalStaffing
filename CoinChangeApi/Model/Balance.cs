using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinChangeApi.Model
{
    public class Balance
    {

        public string asset_id;
        public decimal? total;
        public decimal? available_for_withdrawal;
        public decimal? earn_total;
        public decimal? earn_90d;
        public decimal? earn_30d;
        public decimal? earn_7d;
        public decimal? earn_1d;
        public DateTime? last_payout_date;
        public decimal? last_payout_amount;
    }
}
