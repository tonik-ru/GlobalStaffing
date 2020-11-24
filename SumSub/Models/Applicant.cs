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
        public string VideoRequired { get; set; }
    }

    public class Review
    {
        public bool Reprocessing { get; set; }
        public string CreateDate { get; set; }
        public string ReviewStatus { get; set; }
    }
}
