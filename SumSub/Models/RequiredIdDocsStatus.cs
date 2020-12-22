namespace SumSub.Models
{

    public class RequiredIdDocsStatus
    {
        public IDENTITY IDENTITY { get; set; }
        public SELFIE SELFIE { get; set; }
    }

    public class IDENTITY
    {
        public IdDocReviewresult reviewResult { get; set; }
        public string country { get; set; }
        public string idDocType { get; set; }
        public int[] imageIds { get; set; }
    }

    public class IdDocReviewresult
    {
        public string moderationComment { get; set; }
        public string reviewAnswer { get; set; }
    }

    public class SELFIE
    {
        public string country { get; set; }
        public string idDocType { get; set; }
        public int[] imageIds { get; set; }
    }
}