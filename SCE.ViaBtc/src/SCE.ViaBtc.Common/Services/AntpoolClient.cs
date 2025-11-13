using Newtonsoft.Json;
using SCE.ViaBtc.Common.Models.Antpool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Services
{
    public class AntpoolClient
    {
        private const string BaseUrl = "https://v3.antpool.com";
        private readonly string _token;
        public AntpoolClient(string token)
        {
            _token = token;
        }

        public async Task<BaseResponse> CreateSubAccount(string subAccountName)
        {
            var body = new
            {
                userId = subAccountName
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

            var response = await SendRequest("/api/v3/set/account/add", httpRequestMessage)
                .ConfigureAwait(false);
            var subAccount = JsonConvert.DeserializeObject<BaseResponse>(ContentToString(response.Content));
            return subAccount;
        }

        public async Task<BaseResponse> SetUserId(SetUserIdRequest req)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest($"/api/v3/stats/setUser?userId={req.UserId}&coinType={req.CoinType}", httpRequestMessage)
                .ConfigureAwait(false);
            var setUserId = JsonConvert.DeserializeObject<BaseResponse>(ContentToString(response.Content));
            return setUserId;
        }

        public async Task<BaseResponse> SetCoinType(string coinType)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest($"/api/v3/stats/setCoinType?coinType={coinType}", httpRequestMessage)
                .ConfigureAwait(false);
            var setUserId = JsonConvert.DeserializeObject<BaseResponse>(ContentToString(response.Content));
            return setUserId;
        }

        public async Task<GetUserInfoResponse> GetUserInfo()
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest("/api/v3/stats/current", httpRequestMessage)
                .ConfigureAwait(false);
            var getUserInfo = JsonConvert.DeserializeObject<GetUserInfoResponse>(ContentToString(response.Content));
            return getUserInfo;
        }

        public async Task<BaseResponse> WithdrawAddress(WithdrawAddressRequest req)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                    JsonConvert.SerializeObject(req, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest("/api/v3/set/account/setting/update", httpRequestMessage)
                .ConfigureAwait(false);
            var withdrawAddress = JsonConvert.DeserializeObject<BaseResponse>(ContentToString(response.Content));
            return withdrawAddress;
        }

        public async Task<BaseResponse> MergeAddress(MergeAddressRequest req)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                    JsonConvert.SerializeObject(req, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest("/api/v3/set/account/wallet/merge/update", httpRequestMessage)
                .ConfigureAwait(false);
            var withdrawAddress = JsonConvert.DeserializeObject<BaseResponse>(ContentToString(response.Content));
            return withdrawAddress;
        }

        public async Task<EmailValidateResponse> EmailValidate(string coinType, string token)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest($"/api/v3/email/validate?token={token}&coinType={coinType}", httpRequestMessage)
                .ConfigureAwait(false);
            var emailValidate = JsonConvert.DeserializeObject<EmailValidateResponse>(ContentToString(response.Content));
            return emailValidate;
        }

        public async Task<GetAccountUsersResponse> GetAccountUsers(int page = 1)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest($"/api/v3/set/account/query?pageNum={page}&pageSize=10", httpRequestMessage)
                .ConfigureAwait(false);
            var getAccountUsers = JsonConvert.DeserializeObject<GetAccountUsersResponse>(ContentToString(response.Content));
            return getAccountUsers;
        }

        public async Task<GetAccountWithdrawalSettingsResponse> GetAccountWithdrawalSettings(string userId)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest($"/api/v3/set/account/setting/query?userId={userId}", httpRequestMessage).ConfigureAwait(false);
            var getAccountWithdrawalSettings = JsonConvert.DeserializeObject<GetAccountWithdrawalSettingsResponse>(ContentToString(response.Content));
            return getAccountWithdrawalSettings;
        }

        public async Task<GetAccountMergeWalletResponse> GetAccountMergeWallet(string userId, string coinType, string mergeCoin)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest($"/api/v3/set/account/wallet/merge/query?coinType={coinType}&mergeCoin={mergeCoin}&userId={userId}", httpRequestMessage).ConfigureAwait(false);
            var getAccountWithdrawalSettings = JsonConvert.DeserializeObject<GetAccountMergeWalletResponse>(ContentToString(response.Content));
            return getAccountWithdrawalSettings;
        }

        public async Task<BaseResponse> GenerateApiKey(string userId)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest($"/api/v3/apiSettings/gen?userId={userId}", httpRequestMessage).ConfigureAwait(false);
            var getAccountWithdrawalSettings = JsonConvert.DeserializeObject<BaseResponse>(ContentToString(response.Content));
            return getAccountWithdrawalSettings;
        }

        public async Task<GetApiSettingsResponse> GetApiSettings()
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest($"/api/v3/apiSettings/list", httpRequestMessage).ConfigureAwait(false);
            var getAccountWithdrawalSettings = JsonConvert.DeserializeObject<GetApiSettingsResponse>(ContentToString(response.Content));
            return getAccountWithdrawalSettings;
        }

        public async Task<BaseResponse> ActivateApiKey(string apiKey, string userId)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest($"/api/v3/apiSettings/activate?key={apiKey}&userId={userId}", httpRequestMessage).ConfigureAwait(false);
            var getAccountWithdrawalSettings = JsonConvert.DeserializeObject<BaseResponse>(ContentToString(response.Content));
            return getAccountWithdrawalSettings;
        }

        public async Task<BaseResponse> DeleteApiKey(string apiKey)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest($"/api/v3/apiSettings/delete?key={apiKey}", httpRequestMessage).ConfigureAwait(false);
            var getAccountWithdrawalSettings = JsonConvert.DeserializeObject<BaseResponse>(ContentToString(response.Content));
            return getAccountWithdrawalSettings;
        }

        public async Task<BaseResponse> CreateWatcher(CreateWatcherRequest req)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                      JsonConvert.SerializeObject(req, Formatting.None,
                          new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                      Encoding.UTF8, "application/json"
                  )
            };

            var response = await SendRequest("/api/v3/set/account/observer/create", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<BaseResponse>(ContentToString(response.Content));
            return res;
        }

        public async Task<GetWatcherlinksResponse> GetWatcherlinks(int page, string userId, string coinType = "BTC")
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET")
            };

            var response = await SendRequest($"/api/v3/set/account/observer/list/query?pageNum={page}&pageSize=10&coinType={coinType}&userId={userId}", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<GetWatcherlinksResponse>(ContentToString(response.Content));
            return res;
        }

        public async Task<CoinTypeListResponse> GetCoinTypeList()
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET")
            };

            var response = await SendRequest($"/api/v3/stats/coinTypeList", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<CoinTypeListResponse>(ContentToString(response.Content));
            return res;
        }

        public async Task<GetAccountBalanceResponse> GetAccountBalance()
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest("/api/v3/dashboard/earnings/query", httpRequestMessage).ConfigureAwait(false);
            var getAccountBalance = JsonConvert.DeserializeObject<GetAccountBalanceResponse>(ContentToString(response.Content));
            return getAccountBalance;
        }

        private async Task<HttpResponseMessage> SendRequest(string url, HttpRequestMessage requestBody)
        {
            var handler = new HttpClientHandler();
            handler.CookieContainer = new System.Net.CookieContainer();
            handler.CookieContainer.Add(new Uri(BaseUrl), new System.Net.Cookie("Token", _token));

            using (var client = new HttpClient(handler))
            {
                client.DefaultRequestHeaders.Add("lang", "en");
                requestBody.RequestUri = new Uri(BaseUrl + url);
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
