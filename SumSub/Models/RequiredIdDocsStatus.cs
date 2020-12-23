using System.Collections.Generic;

namespace SumSub.Models
{
    public class RequiredIdDocsStatus
    {
        public IDENTITY IDENTITY { get; set; }
        public SELFIE SELFIE { get; set; }
    }

    public class ReviewResult 
    {
        public string moderationComment { get; set; }
        public string reviewAnswer { get; set; }
        public string[] rejectLabels { get; set; }
        public string reviewRejectType { get; set; }
    }

    public class IDENTITY
    {
        public ReviewResult reviewResult { get; set; }
        public string country { get; set; }
        public string idDocType { get; set; }
        public int[] imageIds { get; set; }
        public Dictionary<string, ReviewResult> imageReviewResults { get; set; }
    }

    public class SELFIE
    {
        public string country { get; set; }
        public string idDocType { get; set; }
        public int[] imageIds { get; set; }
        public Dictionary<string, ReviewResult> imageReviewResults { get; set; }
    }
}