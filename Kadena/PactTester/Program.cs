using PactSharp.Types;
using PactSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json.Nodes;
using System.Text.Json;
using System.Diagnostics.Tracing;
using PactSharp.Services;

namespace PactTester
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            await GetBallance();
            await IsContract();
            //await ComposeTransaction();
            //await LoadBlocks();
        }

        private static async Task GetBallance()
        {
            var sm = new SettingsModel();
            var pactClient = await GetPactClient(Network.Mainnet);

            var _ncs = new NullCacheService();
            var _cqs = new ChainwebQueryService(pactClient, _ncs);

            var res = await _cqs.GetAccountDetailsAsync("0", "coin", new AccountIdentifier("k:5e5195597b27c374bd846d233db82bbfe5ad8913e66fa9d0a9d1a42d404e02ab"), true);

        }

        private static async Task IsContract()
        {
            var sm = new SettingsModel();
            var pactClient = await GetPactClient(Network.Mainnet);

            var _ncs = new NullCacheService();
            var _cqs = new ChainwebQueryService(pactClient, _ncs);


            var res = await _cqs.IsModuleExist("2", "free.btc-oracle-v5");
            res = await _cqs.IsModuleExist("1", "k:5e5195597b27c374bd846d233db82bbfe5ad8913e66fa9d0a9d1a42d404e02ab");
        }

        private static async Task<PactClient> GetPactClient(Network network = Network.Testnet)
        {
            var sm = new SettingsModel();
            sm.Network = network;
            var pactClient = new PactClient();
            await pactClient.UpdateSettings(sm.GenerateClientSettings());
            //var pactClient = new PactClient(new System.Net.Http.HttpClient());
            //await pactClient.UpdateSettings(sm.GenerateClientSettings());
            //return pactClient;
            return pactClient;
        }

        protected static async Task ComposeTransaction()
        {
            var pactClient = await GetPactClient();

            string privateKey = "5b06f081c60cf35bfc5352f20108569bf9b912b77a21f0bb7f9927b8841bcbef";
            string sender = "210cc71810434057db732d25f3d3fa1628d42da6181dd877fdb2091a458c6398";
            string receiver = "k:f64a30044062758d23b9d58fbe8c458bd07a29c1d88517a51580886b22309093";
            decimal amount = 0.01M;
            string chain = "1";
            string toChain = "1";
            bool isCrosschain = toChain != chain;
            //string strCmd = $"(coin.transfer-crosschain \"{sender}\" \"{receiver}\" (read-keyset \"ks\") \"{toChain}\"  {amount})";
            string strCmd = $"(coin.transfer-create \"{sender}\" \"{receiver}\" (read-keyset \"ks\") {amount})";
            if (isCrosschain)
                strCmd = $"(coin.transfer-crosschain \"{sender}\" \"{receiver}\" (read-keyset \"ks\") \"{toChain}\"  {amount})";

            string receiverPubKey = receiver;
            if (receiverPubKey.StartsWith("k:", StringComparison.OrdinalIgnoreCase))
                receiverPubKey = receiverPubKey.Substring(2);

            var cmd1 = pactClient.GenerateExecCommand(chain, strCmd);
            cmd1.Metadata.Sender = sender;
            cmd1.Metadata.ChainId = chain;
            cmd1.Metadata.GasPrice = 0.000001M;
            cmd1.Metadata.GasLimit = 1000;

            var ks = new PactKeyset();
            ks.Keys.Add(receiverPubKey);
            var v1 = JsonValue.Create(ks);
            var n2str = v1.ToJsonString(PactClient.PactJsonOptions);
            var ksn = JsonNode.Parse(n2str);

            cmd1.Payload.Exec.DataAsObject.Add("ks", ksn);


            var ps = new PactSigner(sender);
            cmd1.Signers.Add(ps);
            ps.Capabilities.Add(new PactCapability("coin.GAS"));

            if (isCrosschain)
                ps.Capabilities.Add(new PactCapability("coin.TRANSFER_XCHAIN") { Arguments = new List<object>() { sender, receiver, amount, toChain } });
            else
                ps.Capabilities.Add(new PactCapability("coin.TRANSFER") { Arguments = new List<object> { sender, receiver, amount } });

            cmd1.Nonce = $"{UnixEpoch()}";

            var cmdModel = pactClient.BuildCommand(cmd1);
            var kp = new PactKeypair(privateKey);
            cmdModel.Signatures = new PactSignature[1];
            cmdModel.Signatures[0] = new PactSignature(kp.Sign(cmdModel).ToHexString());
            cmdModel.UpdateHash();

            var resp = await pactClient.ExecuteLocalAsync(cmdModel);

            var sentCommand = JsonSerializer.Deserialize<PactCommand>(cmdModel.JsonEncodedForLocal, PactClient.PactJsonOptions);
            sentCommand.SetCommand(sentCommand.CommandEncoded);
            var resp2 = await pactClient.SendTransactionAsync(sentCommand);
        }

        private static long UnixEpoch()
        {
            return (long)(DateTime.Now - new DateTime(1970, 1, 1)).TotalMilliseconds;
        }

        public static async Task LoadBlocks()
        {
            var r2 = Base64UrlTextEncoder.Decode("SsgjOJtQjlEKYsaw7i2mhbUiWDdT-gtzQdk1Xz1_JQw").ToHexString();
            var pactClient = await GetPactClient();

            var tx1 = await pactClient.PollRequestAsync("1", "ZKUpnP2CpnlT8xhPddvcZB4HGyK5DczWKbKPfYvZ4U4");
            var b1 = await pactClient.GetBlockHeaderAsync("1", tx1.Metadata.BlockHash);
            var pl2 = await pactClient.GetBlockPayloadAsync("1", b1.PayloadHash);
            

            var curHeights = await pactClient.GetCutHeights();
            int chain = 1;

            var blocks = await pactClient.GetBlockHeadersAsync($"{chain}", 3819938, 3819939);
            var pl1 = await pactClient.GetBlockPayloadAsync($"{chain}", blocks.First().PayloadHash);

            foreach (var t in pl2.Transactions)
            {
                var decodedInput = Base64UrlTextEncoder.Decode(t[0]);
                var decodedOutput = Base64UrlTextEncoder.Decode(t[1]);
                var command = JsonSerializer.Deserialize<PactCommand>(decodedInput, PactClient.PactJsonOptions);
                command.Command = JsonSerializer.Deserialize<PactCmd>(command.CommandEncoded, PactClient.PactJsonOptions);
                //var ks = command.Command.Data
                var response = JsonSerializer.Deserialize<PactCommandResponse>(decodedOutput, PactClient.PactJsonOptions);
            }

            //if (command != null && command.CommandEncoded != null && command.Hash != null)
            //{
            //}
        }
    }
}