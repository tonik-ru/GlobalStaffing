#region using

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SumSub.Models;

#endregion

namespace SumSub
{
    public class SumSubClient
    {
        // The description of the authorization method is available here: https://developers.sumsub.com/api-reference/#app-tokens
        private readonly string _sumsubSecretKey = "SUMSUB_SECRET_KEY"; // Example: Hej2ch71kG2kTd1iIUDZFNsO5C1lh5Gq
        private readonly string _sumsubAppToken = "SUMSUB_APP_TOKEN";  // Example: tst:uY0CgwELmgUAEyl4hNWxLngb.0WSeQeiYny4WEqmAALEAiK2qTC96fBad
        private readonly string _sumsubTestBaseUrl = "https://test-api.sumsub.com";  // Please don't forget to change when switching to production

        public SumSubClient(string appToken, string secretKey, bool sandboxEnv)
        {
            _sumsubAppToken = appToken;
            _sumsubSecretKey = secretKey;
        }

        public async Task<Applicant> CreateApplicant(CreateApplicantModel applicantModel)
        {
            Debug.WriteLine("Creating an applicant...");

            // Create the request body
            var requestBody = new HttpRequestMessage(HttpMethod.Post, _sumsubTestBaseUrl)
            {
                Content = new StringContent(
                    JsonConvert.SerializeObject(applicantModel, Formatting.None,
                        new JsonSerializerSettings() { NullValueHandling = NullValueHandling.Ignore }),
                    Encoding.UTF8, "application/json"
                )
            };

            // Get the response
            var response = await SendPost("/resources/applicants?levelName=basic-kyc-level", requestBody).ConfigureAwait(false);
            var applicant = JsonConvert.DeserializeObject<Applicant>(ContentToString(response.Content));

            Debug.WriteLine(response.IsSuccessStatusCode
                ? $"The applicant was successfully created: {applicant.Id}"
                : $"ERROR: {ContentToString(response.Content)}");

            return applicant;
        }

        // https://developers.sumsub.com/api-reference/#getting-applicant-status-api
        public async Task<string> GetApplicantStatus(string applicantId)
        {
            Debug.WriteLine("Getting the applicant status...");

            var response = await SendGet($"/resources/applicants/{applicantId}/requiredIdDocsStatus").ConfigureAwait(false);
            return ContentToString(response.Content);
        }

        public async Task<AccessToken> GetAccessToken(string userID)
        {
            var response = await SendPost($"/resources/accessTokens?userId={userID}", new HttpRequestMessage()).ConfigureAwait(false);

            return JsonConvert.DeserializeObject<AccessToken>(ContentToString(response.Content));
        }

        private async Task<HttpResponseMessage> SendPost(string url, HttpRequestMessage requestBody)
        {

            var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var signature = CreateSignature(ts, HttpMethod.Post, url, RequestBodyToBytes(requestBody));
            var oldprot = ServicePointManager.SecurityProtocol;

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var client = new HttpClient
            {
                BaseAddress = new Uri(_sumsubTestBaseUrl)
            };
            client.DefaultRequestHeaders.Add("X-App-Token", _sumsubAppToken);
            client.DefaultRequestHeaders.Add("X-App-Access-Sig", signature);
            client.DefaultRequestHeaders.Add("X-App-Access-Ts", ts.ToString());

            var response = await client.PostAsync(url, requestBody.Content).ConfigureAwait(false);
            ServicePointManager.SecurityProtocol = oldprot;

            if (!response.IsSuccessStatusCode)
            {
                // https://developers.sumsub.com/api-reference/#errors
                // If an unsuccessful answer is received, please log the value of the "correlationId" parameter.
                // Then perhaps you should throw the exception. (depends on the logic of your code)

                throw new Exception(ContentToString(response.Content));
            }

            // debug
            //var debugInfo = response.Content.ReadAsStringAsync().Result;
            return response;
        }

        private async Task<HttpResponseMessage> SendGet(string url)
        {
            long ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var client = new HttpClient
            {
                BaseAddress = new Uri(_sumsubTestBaseUrl)
            };
            client.DefaultRequestHeaders.Add("X-App-Token", _sumsubAppToken);
            client.DefaultRequestHeaders.Add("X-App-Access-Sig", CreateSignature(ts, HttpMethod.Get, url, null));
            client.DefaultRequestHeaders.Add("X-App-Access-Ts", ts.ToString());

            var response = await client.GetAsync(url).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                // https://developers.sumsub.com/api-reference/#errors
                // If an unsuccessful answer is received, please log the value of the "correlationId" parameter.
                // Then perhaps you should throw the exception. (depends on the logic of your code)

                throw new Exception(ContentToString(response.Content));
            }

            return response;
        }

        private string CreateSignature(long ts, HttpMethod httpMethod, string path, byte[] body)
        {
            Debug.WriteLine("Creating a signature for the request...");

            var hmac256 = new HMACSHA256(Encoding.ASCII.GetBytes(_sumsubSecretKey));

            byte[] byteArray = Encoding.ASCII.GetBytes(ts + httpMethod.Method + path);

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

        private static string ContentToString(HttpContent httpContent)
        {
            return httpContent == null ? "" : httpContent.ReadAsStringAsync().Result;
        }

        private static byte[] RequestBodyToBytes(HttpRequestMessage requestBody)
        {
            return requestBody.Content == null ?
                new byte[] { } : requestBody.Content.ReadAsByteArrayAsync().Result;
        }
    }
}
