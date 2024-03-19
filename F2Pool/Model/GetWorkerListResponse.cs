using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool.Model
{
    public class GetWorkerListResponse : BaseResponse
    {
        public List<WorkerMiningInfo> workers { get; set; }
    }

    public class WorkerMiningInfo
    {
        public HashRateInfo hash_rate_info { get; set; }
        public long last_share_at { get; set; }
        public WorkerStatus status { get; set; }
        public string host { get; set; }
    }

    public enum WorkerStatus
    {
        Online = 0,
        Offline = 1,
        Expired = 2
    }
}
