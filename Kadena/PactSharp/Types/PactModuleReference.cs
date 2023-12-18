using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace PactSharp.Types
{
    public class PactModuleReference
    {
        [JsonPropertyName("refSpec")]
        public List<PactRefSpec> Interfaces { get; set; } = new List<PactRefSpec>();

        [JsonPropertyName("refName")]
        public PactRefSpec Name { get; set; } = new PactRefSpec("", "");

        public override string ToString()
        {
            return Name.ToString();
        }
    }
}