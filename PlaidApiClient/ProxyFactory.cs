using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace PlaidApiClient
{
    public class ProxyFactory
    {
        public static WebProxy CreateProxy(string rawProxy)
        {
            if (string.IsNullOrEmpty(rawProxy))
                return null;
            var spls = rawProxy.Split(':');
            var pr = new WebProxy($"http://{spls[0]}:{spls[1]}");
            pr.Credentials = new NetworkCredential(spls[2], spls[3]);
            return pr;
        }
    }
}