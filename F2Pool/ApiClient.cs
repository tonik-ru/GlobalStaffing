using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using F2Pool.Model;
using Newtonsoft.Json;

namespace F2Pool
{
    public class ApiClient
    {
        private readonly string _baseUrl = @"https://api.f2pool.com";
        private readonly string _token;
        public ApiClient(string token)
        {
            _token = token;
        }

        public async Task<MiningUserInfo> AddNewMiningAccount(string miningAccountName)
        {
            var body = new
            {
                mining_user_name = miningAccountName
            };

            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                    JsonConvert.SerializeObject(body, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest("/v2/mining_user/add", httpRequestMessage)
                .ConfigureAwait(false);
            var subAccount = JsonConvert.DeserializeObject<MiningUserInfo>(ContentToString(response.Content));
            return subAccount;
        }

        public async Task<GetMiningAccountListResponse> GetMiningAccountList()
        {
            var body = new { };

            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                    JsonConvert.SerializeObject(body, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest("/v2/mining_user/list", httpRequestMessage)
                .ConfigureAwait(false);
            var subAccount = JsonConvert.DeserializeObject<GetMiningAccountListResponse>(ContentToString(response.Content));
            return subAccount;
        }

        public async Task<GetHarshrateInformationResponse> GetHarshrateInformation(string miningAccountName, string currency)
        {
            var body = new
            {
                mining_user_name = miningAccountName,
                currency
            };

            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                    JsonConvert.SerializeObject(body, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest("/v2/hash_rate/info", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<GetHarshrateInformationResponse>(ContentToString(response.Content));
            return res;
        }

        public async Task<CreateReadOnlyPageResponse> CreateReadOnlyPage(string miningAccountName, string pageName, string permissions)
        {
            var body = new
            {
                mining_user_name = miningAccountName,
                page_name = pageName,
                permissions
            };

            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                    JsonConvert.SerializeObject(body, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest("/v2/mining_user/read_only_page/add", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<CreateReadOnlyPageResponse>(ContentToString(response.Content));
            return res;
        }

        public async Task<GetHarshrateHistoricalResponse> GetHarshrateHistorical(string miningAccountName, string currency, long interval = 10 * 60, long duration = 3 * 24 * 60 * 60)
        {
            var body = new
            {
                mining_user_name = miningAccountName,
                currency,
                interval,
                duration
            };

            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                    JsonConvert.SerializeObject(body, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest("/v2/hash_rate/history", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<GetHarshrateHistoricalResponse>(ContentToString(response.Content));
            return res;
        }

        public async Task<GetWorkersHarshrateHistoricalResponse> GetWorkersHarshrateHistorical(string miningAccountName, string currency, string workerName, long interval = 10 * 60, long duration = 3 * 24 * 60 * 60)
        {
            var body = new
            {
                mining_user_name = miningAccountName,
                currency,
                interval,
                duration,
                worker_name = workerName
            };

            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                    JsonConvert.SerializeObject(body, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest("/v2/hash_rate/worker/history", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<GetWorkersHarshrateHistoricalResponse>(ContentToString(response.Content));
            return res;
        }

        public async Task<GetWorkerListResponse> GetWorkerList(string miningAccountName, string currency)
        {
            var body = new
            {
                mining_user_name = miningAccountName,
                currency
            };

            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                    JsonConvert.SerializeObject(body, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest("/v2/hash_rate/worker/list", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<GetWorkerListResponse>(ContentToString(response.Content));
            return res;
        }

        public async Task<GetAssetDetailsResponse> GetAssetDetails(string miningAccountName, string currency)
        {
            var body = new
            {
                mining_user_name = miningAccountName,
                currency
            };

            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                    JsonConvert.SerializeObject(body, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest("/v2/assets/balance", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<GetAssetDetailsResponse>(ContentToString(response.Content));
            return res;
        }

        public async Task<ModifyWalletAddressResponse> ModifyWalletAddress(string miningAccountName, List<Wallet> wallets)
        {
            var body = new
            {
                @params = new[]
                {
                    new
                    {
                        mining_user_name = miningAccountName,
                        wallets
                    }
                }
            };

            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                    JsonConvert.SerializeObject(body, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest("/v2/mining_user/wallet/update", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<ModifyWalletAddressResponse>(ContentToString(response.Content));
            return res;
        }

        public async Task<ChangePayoutThresholdResponse> ChangePayoutThreshold(string miningAccountName, string currency, string threshold)
        {
            var body = new
            {
                mining_user_name = miningAccountName,
                currency,
                threshold
            };

            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                    JsonConvert.SerializeObject(body, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest("/v2/mining_user/threshold/update", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<ChangePayoutThresholdResponse>(ContentToString(response.Content));
            return res;
        }

        private async Task<HttpResponseMessage> SendRequest(string url, HttpRequestMessage requestBody)
        {
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("F2P-API-SECRET", _token);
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
