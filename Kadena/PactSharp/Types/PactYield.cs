using System.Collections.Generic;

namespace PactSharp.Types
{
    public class PactYield
    {
        public Dictionary<string, object> Data { get; set; } = new Dictionary<string, object>();
        public PactProvenance Provenance { get; set; }
    }
}