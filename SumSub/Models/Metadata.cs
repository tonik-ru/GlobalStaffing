using Newtonsoft.Json;

namespace SumSub.Models
{
    public class Metadata
    {
        [JsonProperty("key")]
        public string Key { get; set; }

        [JsonProperty("value")]
        public string Value { get; set; }
    }
}