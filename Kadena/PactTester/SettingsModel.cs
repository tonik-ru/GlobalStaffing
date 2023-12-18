using PactSharp.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PactTester
{
    public class SettingsModel
    {
        public Network Network { get; set; } = Network.Testnet;
        public string CustomNetworkEndpoint { get; set; }
        public string CustomNetworkId { get; set; }
        public List<string> Tokens { get; set; } = new List<string>() { "coin" };

        public PactClientSettings GenerateClientSettings()
        {
            return new PactClientSettings(
                network: Network,
                customNetworkRpcEndpoint: CustomNetworkEndpoint,
                customNetworkId: CustomNetworkId);
        }
    }
}
