using emcd.Model;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace emcd
{
    public class ApiClient
    {
        private readonly string _baseUrl = @"https://api.emcd.io";
        private readonly string _apiKey;

        public ApiClient(string apiKey)
        {
            _apiKey = apiKey;
        }

        public async Task<GetInfoResponse> GetInfo()
        {
            var httpRequestMessage = new HttpRequestMessage
            {
                Method = HttpMethod.Get,
            };

            var response = await SendRequest($"/v2/info/{_apiKey}", httpRequestMessage).ConfigureAwait(false);
            var resposeObject = JsonConvert.DeserializeObject<GetInfoResponse>(ContentToString(response.Content));
            return resposeObject;
        }

        public async Task<GetWorkersDetailsResponse> GetWorkersDetails(string coin)
        {
            var httpRequestMessage = new HttpRequestMessage
            {
                Method = HttpMethod.Get,
            };

            var response = await SendRequest($"/v1/{coin}/workers/{_apiKey}", httpRequestMessage).ConfigureAwait(false);
            var resposeObject = JsonConvert.DeserializeObject<GetWorkersDetailsResponse>(ContentToString(response.Content));
            return resposeObject;
        }

        public async Task<GetHashrateResponse> GetHashrate(string coin)
        {
            var httpRequestMessage = new HttpRequestMessage
            {
                Method = HttpMethod.Get,
            };

            var response = await SendRequest($"/v2/{coin}/hashrate/{_apiKey}", httpRequestMessage).ConfigureAwait(false);
            var resposeObject = JsonConvert.DeserializeObject<GetHashrateResponse>(ContentToString(response.Content));
            return resposeObject;
        }

        public async Task<GetRewardsResponse> GetRewards(string coin, int offset = 0, int limit = 20)
        {
            var httpRequestMessage = new HttpRequestMessage
            {
                Method = HttpMethod.Get,
            };

            var response = await SendRequest($"/v1/{coin}/income/{_apiKey}?offset={offset}&limit={limit}", httpRequestMessage).ConfigureAwait(false);
            var resposeObject = JsonConvert.DeserializeObject<GetRewardsResponse>(ContentToString(response.Content));
            return resposeObject;
        }

        public async Task<GetPayoutsResponse> GetPayouts(string coin, int offset = 0, int limit = 20)
        {
            var httpRequestMessage = new HttpRequestMessage
            {
                Method = HttpMethod.Get,
            };

            var response = await SendRequest($"/v1/{coin}/payouts/{_apiKey}?offset={offset}&limit={limit}", httpRequestMessage).ConfigureAwait(false);
            var resposeObject = JsonConvert.DeserializeObject<GetPayoutsResponse>(ContentToString(response.Content));
            return resposeObject;
        }

        private async Task<HttpResponseMessage> SendRequest(string url, HttpRequestMessage requestBody)
        {
            using (var client = new HttpClient())
            {
                var finalUrl = new Uri(_baseUrl + url);
                requestBody.RequestUri = finalUrl;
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
