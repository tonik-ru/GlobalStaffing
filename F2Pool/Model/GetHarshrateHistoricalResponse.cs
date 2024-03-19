using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool.Model
{
    public class GetHarshrateHistoricalResponse : BaseResponse
    {
        public List<MiningHistoryItem> history { get; set; }
    }

    public class MiningHistoryItem
    {
        public long timestamp { get; set; }
        public decimal hash_rate { get; set; }
        public decimal stale_hash_rate { get; set; }
        public decimal delay_hash_rate { get; set; }
        public decimal local_hash_rate { get; set; }
        public decimal normal_reward { get; set; }
        public decimal delay_reward { get; set; }
        public int online_miners { get; set; }
    }
}
