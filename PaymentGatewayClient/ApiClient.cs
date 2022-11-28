using PaymentGatewayClient.Model;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Script.Serialization;

namespace PaymentGatewayClient
{
    public class ApiClient
    {
        private readonly string _baseUrl;
        private readonly JavaScriptSerializer _jss;
        private string _apiKey;
        private string _apiSecret;

        public ApiClient(string baseUrl, string apiKey, string apiSecret)
        {
            _baseUrl = baseUrl;
            _apiKey = apiKey;
            _apiSecret = apiSecret;

            _jss = new JavaScriptSerializer { MaxJsonLength = Int32.MaxValue, RecursionLimit = 500 };
        }

        public async Task<CreateChargeResponse> CreateCharge(CreateChargeRequest chargeRequest)
        {
            var requestBody = new HttpRequestMessage(HttpMethod.Post, _baseUrl)
            {
                Content = new StringContent(
                    _jss.Serialize(chargeRequest),
                    Encoding.UTF8, "application/json"
                )
            };

            var response = await SendRequest($"/api/Payment/CreateCharge", requestBody).ConfigureAwait(false);
            var resp = _jss.Deserialize<CreateChargeResponse>(ContentToString(response.Content));
            return resp;
        }

        public Task<CreateSettleResponse> SettleCharge(CreateSettleRequest settleRequest)
        {
            return Task.Run(async () =>
            {
                var requestBody = new HttpRequestMessage(HttpMethod.Post, _baseUrl)
                {
                    Content = new StringContent(
                        _jss.Serialize(settleRequest),
                        Encoding.UTF8, "application/json"
                    )
                };

                var response = await SendRequest($"/api/Payment/SettleCharge", requestBody).ConfigureAwait(false);
                var resp = _jss.Deserialize<CreateSettleResponse>(ContentToString(response.Content));
                return resp;

            });
        }

        public Task<CreateRefundResponse> CreateRefund(CreateRefundRequest refundRequest)
        {
            return Task.Run(async () =>
            {
                var requestBody = new HttpRequestMessage(HttpMethod.Post, _baseUrl)
                {
                    Content = new StringContent(
                        _jss.Serialize(refundRequest),
                        Encoding.UTF8, "application/json"
                    )
                };

                var response = await SendRequest($"/api/Payment/CreateRefund", requestBody).ConfigureAwait(false);
                var resp = _jss.Deserialize<CreateRefundResponse>(ContentToString(response.Content));
                return resp;

            });
        }

        public Task<SetDataResponse> SetDataRequest(SetDataRequest setDataRequest)
        {
            return Task.Run(async () =>
            {
                var requestBody = new HttpRequestMessage(HttpMethod.Post, _baseUrl)
                {
                    Content = new StringContent(
                        _jss.Serialize(setDataRequest),
                        Encoding.UTF8, "application/json"
                    )
                };

                var response = await SendRequest($"/api/Payment/SetData", requestBody).ConfigureAwait(false);
                var resp = _jss.Deserialize<SetDataResponse>(ContentToString(response.Content));
                return resp;

            });
        }

        public Task<GetDataResponse> GetDataRequest(GetDataRequest getDataRequest)
        {
            return Task.Run(async () =>
            {
                var requestBody = new HttpRequestMessage(HttpMethod.Post, _baseUrl)
                {
                    Content = new StringContent(
                        _jss.Serialize(getDataRequest),
                        Encoding.UTF8, "application/json"
                    )
                };

                var response = await SendRequest($"/api/Payment/GetData", requestBody).ConfigureAwait(false);
                var resp = _jss.Deserialize<GetDataResponse>(ContentToString(response.Content));
                return resp;

            });
        }

        public Task<SaveInvoiceAndGetPaymentResponse> SaveInvoiceAndGetPayment(SaveInvoiceRequest saveInvoiceRequest)
        {
            return Task.Run(async () =>
            {
                var requestBody = new HttpRequestMessage(HttpMethod.Post, _baseUrl)
                {
                    Content = new StringContent(
                        _jss.Serialize(saveInvoiceRequest),
                        Encoding.UTF8, "application/json"
                    )
                };

                var response = await SendRequest($"/api/Payment/SaveInvoiceAndGetPayment", requestBody).ConfigureAwait(false);
                var resp = _jss.Deserialize<SaveInvoiceAndGetPaymentResponse>(ContentToString(response.Content));
                return resp;

            });
        }

        public Task<SaveInvoicePaymentResponse> SaveInvoicePayment(SaveInvoicePaymentRequest saveInvoicePaymentRequest)
        {
            return Task.Run(async () =>
            {
                var requestBody = new HttpRequestMessage(HttpMethod.Post, _baseUrl)
                {
                    Content = new StringContent(
                        _jss.Serialize(saveInvoicePaymentRequest),
                        Encoding.UTF8, "application/json"   
                    )
                };

                var response = await SendRequest($"/api/Payment/SaveInvoicePayment", requestBody).ConfigureAwait(false);
                var resp = _jss.Deserialize<SaveInvoicePaymentResponse>(ContentToString(response.Content));
                return resp;

            });
        }

        public async Task<AuthorizeChargeResponse> AuthorizeCharge(AuthorizeChargeRequest req)
        {
            var requestBody = new HttpRequestMessage(HttpMethod.Post, _baseUrl)
            {
                Content = new StringContent(
                        _jss.Serialize(req),
                        Encoding.UTF8, "application/json"
                    )
            };

            var response = await SendRequest($"/api/Payment/AuthorizeCharge", requestBody).ConfigureAwait(false);
            var resp = _jss.Deserialize<AuthorizeChargeResponse>(ContentToString(response.Content));
            return resp;
        }

        public async Task<GetChargeStatusResponse> GetChargeStatus(GetChargeStatusRequest req)
        {
            var requestBody = new HttpRequestMessage(HttpMethod.Post, _baseUrl)
            {
                Content = new StringContent(
                       _jss.Serialize(req),
                       Encoding.UTF8, "application/json"
                   )
            };

            var response = await SendRequest($"/api/Payment/GetChargeStatus", requestBody).ConfigureAwait(false);
            var resp = _jss.Deserialize<GetChargeStatusResponse>(ContentToString(response.Content));
            return resp;
        }

        private static string ContentToString(HttpContent httpContent)
        {
            return httpContent == null ? "" : httpContent.ReadAsStringAsync().Result;
        }

        private async Task<HttpResponseMessage> SendRequest(string url, HttpRequestMessage requestBody)
        {
            var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var signature = CreateSignature(ts, requestBody.Method, url, RequestBodyToBytes(requestBody));
            var oldprot = ServicePointManager.SecurityProtocol;

            var query = HttpUtility.ParseQueryString(string.Empty);
            query["timestamp"] = ts.ToString();

            var builder = new UriBuilder(_baseUrl + url);
            builder.Query = query.ToString();

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            using (var client = new HttpClient() { Timeout = TimeSpan.FromMinutes(5) })
            {
                client.DefaultRequestHeaders.Add("X-API-KEY", _apiKey);
                client.DefaultRequestHeaders.Add("X-API-SIGNATURE", signature);
                client.DefaultRequestHeaders.Add("UserAgent", "BBA API Client");
                requestBody.RequestUri = new Uri(builder.ToString());
                var response = await client.SendAsync(requestBody).ConfigureAwait(false);
                ServicePointManager.SecurityProtocol = oldprot;

                if (!response.IsSuccessStatusCode)
                {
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
            return requestBody.Content == null ?
                new byte[] { } : requestBody.Content.ReadAsByteArrayAsync().Result;
        }
    }
}
