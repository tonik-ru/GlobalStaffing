using SCE.ViaBtc.Common.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Script.Serialization;

namespace SCE.ViaBtc.Common.Services
{
    public class BBAClient
    {
        private readonly string _baseUrl;
        private readonly JavaScriptSerializer _jss;
        private readonly string _apiKey;
        private readonly string _apiSecret;

        public BBAClient(string baseUrl, string apiKey, string apiSecret)
        {
            _baseUrl = baseUrl;
            _apiKey = apiKey;
            _apiSecret = apiSecret;

            _jss = new JavaScriptSerializer { MaxJsonLength = Int32.MaxValue, RecursionLimit = 500 };
        }

        public async Task<string> SaveNFT(int nftId, IEnumerable<NFTHarvestData> harvestData)
        {
            var body = new
            {
                SaveNFTInput = new
                {
                    id = nftId,
                    harvestData
                }
            };

            var requestBody = new HttpRequestMessage(HttpMethod.Post, _baseUrl)
            {
                Content = new StringContent(
                    _jss.Serialize(body),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest($"/api/User/SaveNFT", requestBody).ConfigureAwait(false);
            return ContentToString(response.Content);
        }

        public async Task<string> GetNFT(int nftId)
        {
            var body = new
            {
                GetNFTsInput = new
                {
                    id = nftId,
                    includeAssset = false
                }
            };

            var requestBody = new HttpRequestMessage(HttpMethod.Post, _baseUrl)
            {
                Content = new StringContent(
                    _jss.Serialize(body),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest($"/api/User/GetNFT", requestBody).ConfigureAwait(false);
            return ContentToString(response.Content);
        }

        private static string ContentToString(HttpContent httpContent)
        {
            return httpContent == null ? "" : httpContent.ReadAsStringAsync().Result;
        }

        private async Task<HttpResponseMessage> SendRequest(string url, HttpRequestMessage requestBody)
        {
            var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var signature = CreateSignature(ts, requestBody.Method, url, RequestBodyToBytes(requestBody));
            var query = HttpUtility.ParseQueryString(string.Empty);
            query["timestamp"] = ts.ToString();

            var builder = new UriBuilder(_baseUrl + url);
            builder.Query = query.ToString();

            using (var client = new HttpClient() { Timeout = TimeSpan.FromMinutes(5) })
            {
                client.DefaultRequestHeaders.Add("X-API-KEY", _apiKey);
                client.DefaultRequestHeaders.Add("X-API-SIGNATURE", signature);
                requestBody.RequestUri = new Uri(builder.ToString());
                System.Net.ServicePointManager.ServerCertificateValidationCallback += delegate { return true; };
                var response = await client.SendAsync(requestBody).ConfigureAwait(false);
                System.Net.ServicePointManager.ServerCertificateValidationCallback = null;

                if (!response.IsSuccessStatusCode)
                {
                    if (response.StatusCode == HttpStatusCode.Unauthorized)
                        throw new Exception(response.ReasonPhrase);

                    throw new Exception(ContentToString(response.Content));
                }

                return response;
            }
        }

        private string CreateSignature(long ts, System.Net.Http.HttpMethod httpMethod, string path, byte[] body)
        {
            var hmac256 = new HMACSHA256(Encoding.ASCII.GetBytes(_apiSecret));

            byte[] byteArray = Encoding.ASCII.GetBytes($"{path}?timestamp={ts}");

            if (body != null)
            {
                // concat arrays: add body to byteArray
                var s = new MemoryStream();
                s.Write(byteArray, 0, byteArray.Length);
                s.Write(body, 0, body.Length);
                byteArray = s.ToArray();
            }

            var result = hmac256.ComputeHash(
                new MemoryStream(byteArray)).Aggregate("", (s, e) => s + String.Format("{0:x2}", e), s => s);

            return result;
        }

        private static byte[] RequestBodyToBytes(HttpRequestMessage requestBody)
        {
            return requestBody.Content == null ? new byte[] { } : requestBody.Content.ReadAsByteArrayAsync().Result;
        }
    }
}