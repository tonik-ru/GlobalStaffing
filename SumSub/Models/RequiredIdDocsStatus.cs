using System.Collections.Generic;

namespace SumSub.Models
{
    public class RequiredIdDocsStatus
    {
        public IdentityDoc IDENTITY { get; set; }
        public IdentityDoc SELFIE { get; set; }
        public IdentityDoc PROOF_OF_RESIDENCE { get; set; }
    }

    public class IdentityDoc
    {
        public ReviewResult reviewResult { get; set; }
        public string country { get; set; }
        public string idDocType { get; set; }
        public int[] imageIds { get; set; }
        public Dictionary<string, ReviewResult> imageReviewResults { get; set; }
    }
}