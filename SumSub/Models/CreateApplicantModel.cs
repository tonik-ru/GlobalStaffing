using System.Collections.Generic;
using Newtonsoft.Json;

namespace SumSub.Models
{
    public class CreateApplicantModel
    {
        [JsonProperty("externalUserId")]
        public string ExternalUserId { get; set; } // An applicant ID on the client side, should be unique.

        [JsonProperty("sourceKey")]
        public string SourceKey { get; set; } // If you want to separate your clients that send applicants, provide this field to distinguish between them.

        [JsonProperty("email")]
        public string Email { get; set; } // Applicant email.

        [JsonProperty("lang")]
        public string Lang { get; set; } // The language in which the applicant should see the result of verification.

        [JsonProperty("metadata")]
        public List<Metadata> Metadata { get; set; } // Additional information that is not displayed to the end user ( Example: [{"key": "keyFromClient", "value": "valueFromClient"}] ).

        [JsonProperty("info")]
        public Info Info { get; set; } // Basic information about the applicant.

        [JsonProperty("fixedInfo")]
        public Info FixedInfo { get; set; } // Basic information about the applicant that we shouldn't change from our side. Has the same attributes as info
    }
}
