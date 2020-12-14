using Newtonsoft.Json;
using SumSub.Enums;

namespace SumSub.Models
{
    public class DocumentMetadata
    {
        [JsonProperty("idDocType")]
        public DocumentTypes IdDocType { get; set; }

        [JsonProperty("idDocSubType")]
        public string IdDocSubType { get; set; } // FRONT_SIDE, BACK_SIDE or null

        [JsonProperty("country")]
        public string Country { get; set; } // 3-letter country code

        [JsonProperty("firstName")]
        public string FirstName { get; set; }

        [JsonProperty("middleName")]
        public string MiddleName { get; set; }

        [JsonProperty("lastName")]
        public string LastName { get; set; }

        [JsonProperty("issuedDate")]
        public string IssuedDate { get; set; } // Issued date (format YYYY-mm-dd, e.g. 2001-09-25)

        [JsonProperty("validUntil")]
        public string ValidUntil { get; set; } // Valid until date (format YYYY-mm-dd, e.g. 2001-09-26)

        [JsonProperty("number")]
        public string Number { get; set; } // Document number

        [JsonProperty("dob")]
        public string Dob { get; set; } // Date of birth

        [JsonProperty("placeOfBirth")]
        public string PlaceOfBirth { get; set; }
    }
}
