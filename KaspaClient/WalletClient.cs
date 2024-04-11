using System;
using Grpc.Core;
using System.Net.Http;
using Kaspawalletd;

namespace Kaspa
{
    public class WalletClient : IDisposable
    {
        public kaspawalletd.kaspawalletdClient Client { get; private set; }
        private Channel channel;

        public WalletClient(string url = "http://localhost:8082")
        {
            channel = new Channel(url,ChannelCredentials.Insecure);
            Client = new kaspawalletd.kaspawalletdClient(channel);
        }
        public void Dispose()
        {
            channel.ShutdownAsync().GetAwaiter().GetResult(); 
        }
    }
}
