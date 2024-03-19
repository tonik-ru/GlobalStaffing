using F2Pool.Model.V1;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool
{
    public class ApiV1Client
    {
        private readonly string _baseUrl = @"https://api.f2pool.com";
        private readonly string _token;
        public ApiV1Client(string token)
        {
            _token = token;
        }

        public async Task<GetAccountInformationResponse> GetAccountInformation(string miningAccountName, string currency)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET")
            };

            var response = await SendRequest($"/{currency}/{miningAccountName}", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<GetAccountInformationResponse>(ContentToString(response.Content));
            return res;
        }

        private async Task<HttpResponseMessage> SendRequest(string url, HttpRequestMessage requestBody)
        {
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("F2P-API-SECRET", _token);
                client.DefaultRequestHeaders.Add("Accept", "application/json");
                requestBody.RequestUri = new Uri(_baseUrl + url);
                var response = await client.SendAsync(requestBody).ConfigureAwait(false);
                return response;
            }
        }

        private static string ContentToString(HttpContent httpContent)
        {
            return httpContent == null ? "" : httpContent.ReadAsStringAsync().Result;
        }
    }
}
