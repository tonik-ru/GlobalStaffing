using System.Collections.Generic;

namespace SumSub.Models
{
    public class WebHookResult
    {
        public string ApplicantId { get; set; }
        public string InspectionId { get; set; }
        public string ApplicantType { get; set; }
        public string CorrelationId { get; set; }
        public string ExternalUserId { get; set; }
        public string Type { get; set; }
        public Reviewresult ReviewResult { get; set; }
        public string ReviewStatus { get; set; }
        public string CreatedAt { get; set; }
    }

    public class Reviewresult
    {
        public string ReviewAnswer { get; set; }
        public string ReviewRejectType { get; set; }
        public List<string> RejectLabels { get; set; }
    }
}
