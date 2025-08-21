using Newtonsoft.Json;
using SCE.ViaBtc.Common.Models.Emcd;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Services
{
    public class EmcdClient
    {
        private const string BaseUrl = "https://endpoint.emcd.io";
        private readonly string _token;
        private readonly string _userAgent;

        public EmcdClient(string token, string userAgent)
        {
            _token = token;
            _userAgent = userAgent;
        }

        public async Task<BaseResponse> CreateSubAccount(string subAccountName)
        {
            var httpRequestMessage = new HttpRequestMessage
            {
                Method = HttpMethod.Post
            };

            var response = await SendRequest($"/profile/subuser/{subAccountName}", httpRequestMessage)
                .ConfigureAwait(false);

            var subAccount = JsonConvert.DeserializeObject<BaseResponse>(ContentToString(response.Content));
            return subAccount;
        }

        public async Task<GetSubusersResponse> GetSubusers()
        {
            var httpRequestMessage = new HttpRequestMessage
            {
                Method = HttpMethod.Get,
            };

            var response = await SendRequest($"/profile/subusers", httpRequestMessage).ConfigureAwait(false);
            var resposeObject = JsonConvert.DeserializeObject<GetSubusersResponse>(ContentToString(response.Content));
            return resposeObject;
        }

        public async Task<GetConfigResponse> GetConfig()
        {
            var httpRequestMessage = new HttpRequestMessage
            {
                Method = HttpMethod.Get,
            };

            var response = await SendRequest($"/coin/config", httpRequestMessage).ConfigureAwait(false);
            var resposeObject = JsonConvert.DeserializeObject<GetConfigResponse>(ContentToString(response.Content));
            return resposeObject;
        }

        internal async Task<GetPersonalAddressResponse> GetPersonalAddress(int old_id, string network_id)
        {
            var httpRequestMessage = new HttpRequestMessage
            {
                Method = HttpMethod.Get,
            };

            var response = await SendRequest($"/address/get_personal_address/{old_id}?network={network_id}", httpRequestMessage).ConfigureAwait(false);
            var responseString = PutResponseToField("addresses", ContentToString(response.Content));
            var resposeObject = JsonConvert.DeserializeObject<GetPersonalAddressResponse>(responseString);
            return resposeObject;
        }

        public async Task<CreatePersonalAddressResponse> CreatePersonalAddress(CreatePersonalAddressRequest createPersonalAddressRequest)
        {
            var old_id = createPersonalAddressRequest.old_id.Value;
            createPersonalAddressRequest.old_id = null;
            var headers = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(createPersonalAddressRequest.secret_key))
            {
                headers.Add("secret-key", createPersonalAddressRequest.secret_key);
                createPersonalAddressRequest.secret_key = null;
                headers.Add("secret-value", createPersonalAddressRequest.secret_value);
                createPersonalAddressRequest.secret_value = null;
            }
            var httpRequestMessage = new HttpRequestMessage
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                   JsonConvert.SerializeObject(createPersonalAddressRequest, Formatting.None,
                       new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                   Encoding.UTF8, "application/json"
               )
            };

            var response = await SendRequest($"/address/create_personal_address_action_add_or_full_update/{old_id}", httpRequestMessage, headers)
                .ConfigureAwait(false);
            var resposeObject = JsonConvert.DeserializeObject<CreatePersonalAddressResponse>(ContentToString(response.Content));
            return resposeObject;
        }

        public async Task<PersonalAddressResponse> EmailValidate(string emailCode)
        {
            var httpRequestMessage = new HttpRequestMessage
            {
                Method = HttpMethod.Post
            };

            var response = await SendRequest($"/address/apply_personal_address_action_add_or_full_update/{emailCode}", httpRequestMessage)
                .ConfigureAwait(false);

            var subAccount = JsonConvert.DeserializeObject<PersonalAddressResponse>(ContentToString(response.Content));
            return subAccount;
        }

        public async Task<PersonalAddressResponse> MinorUpdatePersonalAddress(MinorUpdatePersonalAddressRequest minorUpdatePersonalAddressRequest)
        {
            var old_id = minorUpdatePersonalAddressRequest.old_id.Value;
            minorUpdatePersonalAddressRequest.old_id = null;
            var httpRequestMessage = new HttpRequestMessage
            {
                Method = new HttpMethod("POST"),
                Content = new StringContent(
                   JsonConvert.SerializeObject(minorUpdatePersonalAddressRequest, Formatting.None,
                       new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                   Encoding.UTF8, "application/json"
               )
            };

            var response = await SendRequest($"/address/minor_update_personal_address/{old_id}", httpRequestMessage)
                .ConfigureAwait(false);
            var resposeObject = JsonConvert.DeserializeObject<PersonalAddressResponse>(ContentToString(response.Content));
            return resposeObject;
        }

        public async Task<GetApiKeyResponse> GetApiKey(string id)
        {
            var httpRequestMessage = new HttpRequestMessage
            {
                Method = HttpMethod.Get,
            };

            var response = await SendRequest($"/profile/apikey/{id}", httpRequestMessage).ConfigureAwait(false);
            var resposeObject = JsonConvert.DeserializeObject<GetApiKeyResponse>(ContentToString(response.Content));
            return resposeObject;
        }

        public async Task<GetApiKeyResponse> GenerateApiKey(string id)
        {
            var httpRequestMessage = new HttpRequestMessage
            {
                Method = HttpMethod.Post
            };

            var response = await SendRequest($"/profile/apikey/{id}", httpRequestMessage).ConfigureAwait(false);
            var resposeObject = JsonConvert.DeserializeObject<GetApiKeyResponse>(ContentToString(response.Content));
            return resposeObject;
        }

        public async Task<RefreshTokenResponse> RefreshToken(string accessToken, string refreshToken)
        {
            var body = new
            {
                access_token = accessToken,
                refresh_token = refreshToken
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

            var response = await SendRequest("/auth/refresh", httpRequestMessage)
                .ConfigureAwait(false);
            var subAccount = JsonConvert.DeserializeObject<RefreshTokenResponse>(ContentToString(response.Content));
            return subAccount;
        }

        private string PutResponseToField(string fieldName, string responseString)
        {
            if (!responseString.StartsWith("["))
                return responseString;
            return $"{{\"{fieldName}\": {responseString}}}";
        }

        private async Task<HttpResponseMessage> SendRequest(string url, HttpRequestMessage requestBody, IDictionary<string, string> addictHeaders = null)
        {
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("X-Access-Token", _token);
                if (!string.IsNullOrEmpty(_userAgent))
                    client.DefaultRequestHeaders.UserAgent.ParseAdd(_userAgent);
                if (addictHeaders?.Any() == true)
                {
                    foreach (var item in addictHeaders)
                    {
                        client.DefaultRequestHeaders.Add(item.Key, item.Value);
                    }
                }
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
