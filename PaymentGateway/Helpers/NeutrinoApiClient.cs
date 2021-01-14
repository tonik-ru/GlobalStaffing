#region using

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using PaymentGateway.Models.Neutrino;

#endregion


namespace PaymentGateway.Helpers
{
    public class NeutrinoApiClient
    {
        private const string NeutrinoApiBaseUrl = "https://neutrinoapi.net";
        private readonly string _userId;
        private readonly string _apiKey;

        public NeutrinoApiClient(string userId, string apiKey)
        {
            _userId = userId;
            _apiKey = apiKey;
        }

        #region Api Methods


        #region Sync

        /// <summary>
        /// Perform a BIN (Bank Identification Number) or IIN (Issuer Identification Number) lookup. See: https://www.neutrinoapi.com/api/bin-lookup/
        /// </summary>
        /// <param name="binNumber">Required parameter: The BIN or IIN number (the first 6 digits of a credit card number)</param>
        /// <param name="customerIp">Optional parameter: Pass in the customers IP address and we will return some extra information about them</param>
        /// <return>Returns the Models.BINLookupResponse response from the API call</return>
        public BinLookup BinLookup(string binNumber, string customerIp = null)
        {
            return BinLookupAsync(binNumber, customerIp).GetAwaiter().GetResult();
        }

        #endregion

        #region Async

        /// <summary>
        /// Perform a BIN (Bank Identification Number) or IIN (Issuer Identification Number) lookup. See: https://www.neutrinoapi.com/api/bin-lookup/
        /// </summary>
        /// <param name="binNumber">Required parameter: The BIN or IIN number (the first 6 digits of a credit card number)</param>
        /// <param name="customerIp">Optional parameter: Pass in the customers IP address and we will return some extra information about them</param>
        /// <return>Returns the Models.BINLookupResponse response from the API call</return>
        private Task<BinLookup> BinLookupAsync(string binNumber, string customerIp = null)
        {
            return Task.Run(async () =>
            {
                var parameters = new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>( "output-case", "camel" ),
                    new KeyValuePair<string, string>( "bin-number", binNumber ),
                    new KeyValuePair<string, string>( "customer-ip", customerIp )
                };

                var requestBody = new HttpRequestMessage(HttpMethod.Post, NeutrinoApiBaseUrl)
                {
                    Content = new FormUrlEncodedContent(parameters)
                };


                var response = await SendPost($"/bin-lookup", requestBody).ConfigureAwait(false);
                var applicant = JsonConvert.DeserializeObject<BinLookup>(ContentToString(response.Content));

                return applicant;
            });
        }

        #endregion


        #endregion

        #region Help Methods

        private async Task<HttpResponseMessage> SendPost(string url, HttpRequestMessage requestBody)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            using (var client = new HttpClient { BaseAddress = new Uri(NeutrinoApiBaseUrl) })
            {
                client.DefaultRequestHeaders.Add("user-id", _userId);
                client.DefaultRequestHeaders.Add("api-key", _apiKey);

                var response = await client.PostAsync(url, requestBody.Content).ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception(ContentToString(response.Content));
                }

                return response;
            }
        }

        private static string ContentToString(HttpContent httpContent)
        {
            return httpContent == null ? "" : httpContent.ReadAsStringAsync().Result;
        }

        #endregion

    }
}