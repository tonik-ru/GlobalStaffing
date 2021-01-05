using System.Collections.Generic;

namespace SumSub.Models
{
    public class Applicant
    {
        public string Id { get; set; }
        public string CreatedAt { get; set; }
        public string ClientId { get; set; }
        public string InspectionId { get; set; }
        public string ExternalUserId { get; set; }
        public Info Info { get; set; }
        public string Email { get; set; }
        public RequiredIdDocs RequiredIdDocs { get; set; }
        public Review Review { get; set; }
        public string Type { get; set; }
        public List<Metadata> Metadata { get; set; }
        public ApplicantRiskLevel ApplicantRiskLevel { get; set; }
    }

    public class ApplicantRiskLevel
    {
        public string RiskLevel { get; set; }
        public RiskScoreInfo RiskScoreInfo { get; set; }
    }

    public class RiskScoreInfo
    {
        public string Answer { get; set; }
        public decimal RiskScore { get; set; }
        public System.DateTime ModifiedAt { get; set; }
        public List<RiskScoreItem> RiskScoreItems { get; set; }
    }

    public class RiskScoreItem
    {
        public string Answer { get; set; }
        public decimal RiskScore { get; set; }
        public string Category { get; set; }
    }

    public class RequiredIdDocs
    {
        public List<string> ExcludedCountries { get; set; }
        public List<DocSet> DocSets { get; set; }
    }

    public class DocSet
    {
        public string IdDocSetType { get; set; }
        public List<string> Types { get; set; }
        public List<string> SubTypes { get; set; }
        public List<Field> Fields { get; set; }
        public string VideoRequired { get; set; }
    }

    public class Field
    {
        public string Name { get; set; }
        public bool Required { get; set; }
    }

    public class Review
    {
        public string ReviewId { get; set; }
        public bool Reprocessing { get; set; }
        public System.DateTime CreateDate { get; set; }
        public ReviewResult ReviewResult { get; set; }
        public int NotificationFailureCnt { get; set; }
        public int Priority { get; set; }
        public bool AutoChecked { get; set; }
    }

    public class DocImg {
        public string Mime { get; set; }
        public string Content { get; set; }
    }
}
