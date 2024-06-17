using Protowire;
using Grpc.Core;
using System;
using System.Threading.Tasks;

namespace Kaspa;

public class KaspadClient : IDisposable
{
    protected Channel channel;
    public RPC.RPCClient Client;
    public KaspadClient(string url = "http://localhost:16110")
    {
        Uri uri = new Uri(url);
        channel = new Channel(uri.Host, uri.Port, ChannelCredentials.Insecure);
        Client = new RPC.RPCClient(channel);
    }

    public void Dispose()
    {
        channel.ShutdownAsync().GetAwaiter().GetResult();
    }
    public Task ShutdownAsync()
    {
        return ((ChannelBase)(object)channel).ShutdownAsync();
    }
}

//public static class Clients
//{
//    static kaspawalletd.kaspawalletdClient KaspawalletdClient(string url = "http://localhost:8082")
//    {
//        using var kaspawalletChannel = GrpcChannel.ForAddress(url);
//        return new kaspawalletd.kaspawalletdClient(kaspawalletChannel);
//    }
//}