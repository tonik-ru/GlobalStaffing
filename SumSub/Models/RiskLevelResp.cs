using System.Collections.Generic;

namespace SumSub.Models
{
    public class RiskLevelResp
    {
        public string RiskLevel { get; set; }
        public List<Entry> Entries { get; set; }
    }

    public class Entry
    {
        public string Id { get; set; }
        public string CreatedAt { get; set; }
        public string Comment { get; set; }
        public string RiskLevel { get; set; }
    }
}
