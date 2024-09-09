using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NonKycApi
{
    public partial class Client
    {
        public string ApiKey { get; set; }
        public string ApiSecret { get; set; }

        partial void PrepareRequest(System.Net.Http.HttpClient client, System.Net.Http.HttpRequestMessage request, string url)
        {
            var auth = "Basic " + Convert.ToBase64String(Encoding.Default.GetBytes($"{ApiKey}:{ApiSecret}"));
            request.Headers.Add("Authorization", auth);
        }
    }
}
