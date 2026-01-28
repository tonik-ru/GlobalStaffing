#region using

using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SCE.ViaBtc.Common.Models.ViaBtc;

#endregion

namespace SCE.ViaBtc.Common.Services
{
    public class ViaBtcClient
    {
        private const string BaseUrl = "https://www.viabtc.com";
        private readonly string _token;
        public ViaBtcClient(string token)
        {
            _token = token;
        }

        public async Task<CreateSubAccountResponse> CreateSubAccount(string subAccountName)
        {
            var body = new
            {
                account = subAccountName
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

            var response = await SendRequest("/res/account/user/manage", httpRequestMessage)
                .ConfigureAwait(false);
            var subAccount = JsonConvert.DeserializeObject<CreateSubAccountResponse>(ContentToString(response.Content));
            return subAccount;

        }

        public async Task<BaseResponse> WithdrawAddress(WithdrawAddressRequest req)
        {
            req.address = req.withdraw_address;
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                    JsonConvert.SerializeObject(req, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest("/res/wallet/v1/withdraw/address", httpRequestMessage)
                .ConfigureAwait(false);
            var withdrawAddress = JsonConvert.DeserializeObject<BaseResponse>(ContentToString(response.Content));
            return withdrawAddress;
        }

        public async Task<BaseResponse> SetMinimalPayment(SetMinimalPaymentRequest req)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("PUT"),
                Content = new StringContent(
                    JsonConvert.SerializeObject(req, Formatting.None,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest("/res/wallet/withdraw/minimal/payment", httpRequestMessage).ConfigureAwait(false);
            var setMinimalPayment = JsonConvert.DeserializeObject<BaseResponse>(ContentToString(response.Content));
            return setMinimalPayment;

        }

        public async Task<BaseResponse> SetUserId(SetUserIdRequest req)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("PUT"),
                Content = new StringContent(
                        JsonConvert.SerializeObject(req, Formatting.None,
                            new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                        Encoding.UTF8, "application/json"
                    )
            };

            var response = await SendRequest("/res/account/user", httpRequestMessage)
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

            var response = await SendRequest("/res/account/user/info", httpRequestMessage)
                .ConfigureAwait(false);
            var getUserInfo = JsonConvert.DeserializeObject<GetUserInfoResponse>(ContentToString(response.Content));
            return getUserInfo;
        }

        public async Task<GetAccountUsersResponse> GetAccountUsers(int page = 1)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest($"/res/account/user?page={page}&limit=50&visible=true", httpRequestMessage)
                .ConfigureAwait(false);
            var getAccountUsers = JsonConvert.DeserializeObject<GetAccountUsersResponse>(ContentToString(response.Content));
            return getAccountUsers;
        }

        public async Task<BaseResponse> RequestEmailCode()
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest("/res/common/email/code?business=change_withdraw_address", httpRequestMessage)
                .ConfigureAwait(false);
            var requestEmailCode = JsonConvert.DeserializeObject<BaseResponse>(ContentToString(response.Content));
            return requestEmailCode;
        }

        public async Task<GetAccountBalanceResponse> GetAccountBalance()
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest("/res/wallet/balance", httpRequestMessage).ConfigureAwait(false);
            var getAccountBalance = JsonConvert.DeserializeObject<GetAccountBalanceResponse>(ContentToString(response.Content));
            return getAccountBalance;
        }

        public async Task<GetAccountWithdrawalSettingsResponse> GetAccountWithdrawalSettings()
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest("/res/wallet/withdraw/address", httpRequestMessage).ConfigureAwait(false);
            var getAccountWithdrawalSettings = JsonConvert.DeserializeObject<GetAccountWithdrawalSettingsResponse>(ContentToString(response.Content));
            return getAccountWithdrawalSettings;
        }

        public async Task<GetAccountWithdrawalHistoryResponse> GetAccountWithdrawalHistory(int page = 1)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest($"/res/wallet/withdraw/history?page={page}&limit=50", httpRequestMessage)
                .ConfigureAwait(false);
            var getAccountWithdrawalHistory = JsonConvert.DeserializeObject<GetAccountWithdrawalHistoryResponse>(ContentToString(response.Content));
            return getAccountWithdrawalHistory;
        }

        public async Task<GetWatcherResponse> GetWatchers(int page = 1)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET"),
            };

            var response = await SendRequest($"/res/setting/observer?page={page}&limit=20", httpRequestMessage)
                .ConfigureAwait(false);
            var getAccountWithdrawalHistory = JsonConvert.DeserializeObject<GetWatcherResponse>(ContentToString(response.Content));
            return getAccountWithdrawalHistory;
        }

        public async Task<CreateWatcherResponse> CreateWatcher(CreateWatcherRequest req)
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

            var response = await SendRequest("/res/setting/observer", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<CreateWatcherResponse>(ContentToString(response.Content));
            return res;
        }

        #region Help Methods

        private async Task<HttpResponseMessage> SendRequest(string url, HttpRequestMessage requestBody)
        {
            var handler = new HttpClientHandler();
            handler.CookieContainer = new System.Net.CookieContainer();
            handler.CookieContainer.Add(new Uri(BaseUrl), new System.Net.Cookie("token", _token));

            using (var client = new HttpClient(handler))
            {
                client.DefaultRequestHeaders.Add("Authorization", _token);
                requestBody.RequestUri = new Uri(BaseUrl + url);
                var response = await client.SendAsync(requestBody).ConfigureAwait(false);
                return response;
            }
        }


        private static string ContentToString(HttpContent httpContent)
        {
            return httpContent == null ? "" : httpContent.ReadAsStringAsync().Result;
        }

        private static byte[] RequestBodyToBytes(HttpRequestMessage requestBody)
        {
            return requestBody.Content == null ?
                new byte[] { } : requestBody.Content.ReadAsByteArrayAsync().Result;
        }

        #endregion
    }
}
