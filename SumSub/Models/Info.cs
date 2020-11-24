using System.Collections.Generic;
using Newtonsoft.Json;

namespace SumSub.Models
{
    public class Info
    {
        [JsonProperty("firstName")]
        public string FirstName { get; set; }

        [JsonProperty("lastName")]
        public string LastName { get; set; }

        [JsonProperty("middleName")]
        public string MiddleName { get; set; }

        [JsonProperty("legalName")]
        public string LegalName { get; set; }

        [JsonProperty("gender")]
        public string Gender { get; set; }

        [JsonProperty("dob")]
        public string Dob { get; set; } // Date of birth (format YYYY-mm-dd, e.g. 2001-09-25).

        [JsonProperty("placeOfBirth")]
        public string PlaceOfBirth { get; set; }

        [JsonProperty("countryOfBirth")]
        public string CountryOfBirth { get; set; }

        [JsonProperty("stateOfBirth")]
        public string StateOfBirth { get; set; }

        [JsonProperty("country")]
        public string Country { get; set; } // Alpha-3 country code (e.g. DEU or RUS) 

        [JsonProperty("nationality")]
        public string Nationality { get; set; } // Alpha-3 country code 

        [JsonProperty("phone")]
        public string Phone { get; set; }

        [JsonProperty("addresses")]
        public List<Addresses> Addresses { get; set; }
    }
}