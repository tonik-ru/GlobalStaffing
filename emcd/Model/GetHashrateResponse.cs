using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace emcd.Model
{
    public class GetHashrateResponse : BaseResponse
    {
        public int active { get; set; }
        public Data data { get; set; }
        public int lastbeat { get; set; }
        public string status { get; set; }
    }

    public class Data
    {
        public Hrs hrs { get; set; }
    }

    public class Hrs
    {
        public HrsInfo day { get; set; }
        public HrsInfo hour { get; set; }
        public HrsInfo month { get; set; }
        public HrsInfo week { get; set; }
    }

    public class HrsInfo
    {
        public IDictionary<long, ulong> tsHrs { get; set; }
        public IDictionary<long, ulong> tsHrsAvg { get; set; }
        public IDictionary<long, decimal> rejects { get; set; }
        public IDictionary<long, decimal> rejectsAvg { get; set; }
        public long currHr { get; set; }
        public long avgHr { get; set; }
        public long avgHr1 { get; set; }
        public long avgHr2 { get; set; }
        public float reject { get; set; }
    }
}
