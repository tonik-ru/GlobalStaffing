using System.Text.Json.Serialization;
using YamlDotNet.Core;
using YamlDotNet.Serialization;

namespace PactSharp.Types
{
    public class ChainwebMetadata
    {
        [YamlMember(ScalarStyle = ScalarStyle.DoubleQuoted)]
        public string ChainId { get; set; }
        public string Sender { get; set; }
        public int GasLimit { get; set; }
        public decimal GasPrice { get; set; }
        public double Ttl { get; set; }
        public double CreationTime { get; set; }

        [JsonConstructor]
        public ChainwebMetadata(string chainId, string sender, int gasLimit, decimal gasPrice, double ttl, double creationTime)
        {
            ChainId = chainId;
            Sender = sender;
            GasLimit = gasLimit;
            GasPrice = gasPrice;
            Ttl = ttl;
            CreationTime = creationTime;
        }
    }
}