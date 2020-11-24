using Newtonsoft.Json;

namespace SumSub.Models
{
    public class Addresses
    {

        [JsonProperty("country")]
        public string Country { get; set; } // Alpha-3 country code (e.g. DEU or RUS) 

        [JsonProperty("postCode")]
        public string PostalCode { get; set; }

        [JsonProperty("town")]
        public string Town { get; set; }

        [JsonProperty("street")]
        public string Street { get; set; }

        [JsonProperty("subStreet")]
        public string SubStreet { get; set; }

        [JsonProperty("state")]
        public string State { get; set; }

        [JsonProperty("buildingName")]
        public string BuildingName { get; set; }

        [JsonProperty("flatNumber")]
        public string FlatNumber { get; set; }

        [JsonProperty("buildingNumber")]
        public string BuildingNumber { get; set; }

        [JsonProperty("startDate")]
        public string StartDate { get; set; } // Start date of stay in current building (format YYYY-mm-dd, e.g. 2001-09-25).

        [JsonProperty("endDate")]
        public string EndDate { get; set; } // End date of stay in current building (format YYYY-mm-dd, e.g. 2002-10-26).
    }
}