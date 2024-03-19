using F2Pool.Model.Web;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace F2Pool
{
    public class WebApiClient
    {
        private readonly string _baseUrl = @"https://www.f2pool.com";
        private readonly string _cookie;
        public WebApiClient(string cookie)
        {
            _cookie = cookie;
        }

        public async Task<BaseWebResponse> ChangeAddress(ChangeAddressRequest reuestData)
        {
            var content = new FormUrlEncodedContent(ToKeyValues(reuestData));

            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = content
            };

            var response = await SendRequest("/user/account/wallet?action=change_address", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<BaseWebResponse>(ContentToString(response.Content));
            return res;
        }

        public async Task<BaseWebResponse> CancelChangeAddress(ChangeAddressRequest reuestData)
        {
            var content = new FormUrlEncodedContent(ToKeyValues(reuestData));

            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("POST"),
                Content = content
            };

            var response = await SendRequest("/user/account/wallet?action=cancel_change_address", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<BaseWebResponse>(ContentToString(response.Content));
            return res;
        }

        public async Task<BaseWebResponse> EmailValidate(string url)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET")
            };

            var response = await SendRequest(HttpUtility.HtmlDecode(url), httpRequestMessage, false)
                .ConfigureAwait(false);
            var html = ContentToString(response.Content);
            return new BaseWebResponse { status = html.Contains("address has been changed successfully") ? "ok" : "unclear" };
        }

        public async Task<LoadWalletResponse> LoadWallet(string userName, string currency)
        {
            var httpRequestMessage = new HttpRequestMessage()
            {
                Method = new HttpMethod("GET")
            };

            var response = await SendRequest($"/user/account/wallet?action=load_wallet&account={userName}&currency={currency}", httpRequestMessage)
                .ConfigureAwait(false);
            var res = JsonConvert.DeserializeObject<LoadWalletResponse>(ContentToString(response.Content));
            return res;
        }

        private async Task<HttpResponseMessage> SendRequest(string url, HttpRequestMessage requestBody, bool xRequest = true)
        {
            var handler = new HttpClientHandler();
            handler.CookieContainer = new System.Net.CookieContainer();
            handler.CookieContainer.Add(new Uri(_baseUrl), new System.Net.Cookie("ss_id", _cookie));

            using (var client = new HttpClient(handler))
            {
                if (xRequest)
                    client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
                //requestBody.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/x-www-form-urlencoded"));
                requestBody.RequestUri = new Uri(_baseUrl + url);
                var response = await client.SendAsync(requestBody).ConfigureAwait(false);
                return response;
            }
        }

        private static string ContentToString(HttpContent httpContent)
        {
            return httpContent == null ? "" : httpContent.ReadAsStringAsync().Result;
        }

        private Dictionary<string, string> ToKeyValues(object obj)
        {
            var keyvalues = obj.GetType()
                .GetProperties()
                .Where(x => x.GetValue(obj) != null)
                .ToDictionary(x => x.Name, x => $"{x.GetValue(obj)}");
            return keyvalues;
        }
    }
}
