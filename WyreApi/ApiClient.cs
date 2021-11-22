using RestSharp;
using RestSharp.Serialization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using WyreApi.Model;
using WyreApi.Utils;

namespace WyreApi
{
    public class ApiClient
    {
        private RestClient client;
        private string apiKey;
        private string apiSecret;
        private IRestSerializer serializer;

        public ApiClient(string apiKey, string apiSecret, ApiEnvironment env = ApiEnvironment.Production)
        {
            string url = env == ApiEnvironment.Sandbox ? "https://api.testwyre.com"
                : "https://api.sendwyre.com";

            client = new RestClient(url);
            serializer = new JsonNetSerializer();
            client.UseSerializer(() => serializer);
            this.apiKey = apiKey;
            this.apiSecret = apiSecret;
        }

        public async Task<AccountInfo> CreateAccount(CreateAccountRequest reqDto)
        {
            var req = new RestRequest($"/v3/accounts", Method.POST);
            var res = await ExecuteRequest<AccountInfo>(req, reqDto, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<AccountInfo> GetMasterAccount()
        {
            var req = new RestRequest($"/v2/account", Method.GET);
            var res = await ExecuteRequest<AccountInfo>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<List<string>> GetSupportedCountries()
        {
            var req = new RestRequest($"/v3/widget/supportedCountries", Method.GET);
            var res = await ExecuteRequest<List<string>>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<AccountInfo> GetAccount(string accountId, bool masquerade = false)
        {
            var req = new RestRequest($"/v3/accounts/{accountId}?masqueradeAs={accountId}", Method.GET);
            if (masquerade)
                req.AddQueryParameter("masqueradeAs", accountId);
            var res = await ExecuteRequest<AccountInfo>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<CheckLimitsResponse> CheckLimits(CheckLimitsRequest reqDto)
        {
            var req = new RestRequest($"/v3/widget/limits/calculate", Method.POST);
            var r1 = new { profileFields = reqDto.AccountId };
            var res = await ExecuteRequest<CheckLimitsResponse>(req, r1, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<dynamic> GetLimits()
        {
            var req = new RestRequest($"/v3/limits", Method.GET);
            var res = await ExecuteRequest<dynamic>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<AccountInfo> UpdateAccount(string accountId, CreateAccountRequest reqDto, bool masquerade = false)
        {
            var req = new RestRequest($"/v3/accounts/{accountId}", Method.POST);
            if (masquerade)
                req.AddQueryParameter("masqueradeAs", accountId);
            var r1 = new { profileFields = reqDto.ProfileFields };
            var res = await ExecuteRequest<AccountInfo>(req, r1, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<CreateApiKeyResponse> CreateApiKey(string masqueradeAs = null)
        {
            var req = new RestRequest($"/v2/apiKeys", Method.POST);
            if (!string.IsNullOrEmpty(masqueradeAs))
                req.AddQueryParameter("masqueradeAs", masqueradeAs);
            var res = await ExecuteRequest<CreateApiKeyResponse>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<object> UploadDocument(string accountId, string fieldId, string filePath, string contentType, bool masquerade = false)
        {
            byte[] bytes = System.IO.File.ReadAllBytes(filePath);
            var req = new RestRequest($"/v3/accounts/{accountId}/{fieldId}", Method.POST);
            if (masquerade)
                req.AddQueryParameter("masqueradeAs", accountId);
            req.AddParameter(contentType, bytes, ParameterType.RequestBody);
            return await ExecuteRequest<object>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
        }

        public async Task<object> CreatePaymentMethod(string accountId, string publicToken, bool masquerade = false)
        {
            var req = new RestRequest($"/v2/paymentMethods", Method.POST);
            if (masquerade)
                req.AddQueryParameter("masqueradeAs", accountId);
            var r = new { publicToken, paymentMethodType = "LOCAL_TRANSFER", country = "US" };
            var res = await ExecuteRequest<object>(req, r, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<ProcessCardResponse> ProcessCard(ProcessCardRequest r)
        {
            var req = new RestRequest($"/v3/debitcard/process/partner", Method.POST);
            var res = await ExecuteRequest<ProcessCardResponse>(req, r, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<RefundOrderResponse> RefundOrder(RefundOrderRequest r)
        {
            var req = new RestRequest($"/v3/orders/{r.OrderId}/refund/partner", Method.POST);
            var res = await ExecuteRequest<RefundOrderResponse>(req, r, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<RefundOrderResponse> GetRefundDetails(string orderId)
        {
            var req = new RestRequest($"/v3/orders/{orderId}/refund/partner", Method.GET);
            var res = await ExecuteRequest<RefundOrderResponse>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }


        public async Task<CreateWalletOrderReservationResponse> CreateWalletOrderReservation(CreateWalletOrderReservationRequest r)
        {
            var req = new RestRequest($"/v3/orders/reserve", Method.POST);
            var res = await ExecuteRequest<CreateWalletOrderReservationResponse>(req, r, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<OrderInfo> GetOrderInfo(string orderId)
        {
            var req = new RestRequest($"/v3/orders/{orderId}", Method.GET);
            var res = await ExecuteRequest<OrderInfo>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<SubAccountInfo> CreateSubAccount(CreateSubAccountRequest r)
        {
            var req = new RestRequest($"/v2/wallets", Method.POST);
            var res = await ExecuteRequest<SubAccountInfo>(req, r, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<List<SubAccountInfo>> GetSubAccounts()
        {
            var req = new RestRequest($"/v2/wallets", Method.GET,DataFormat.Json);
            var res = await ExecuteRequest<SubAccountList>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res?.Data;
        }

        public async Task<SubAccountInfo> GetSubAccount(string id)
        {
            var req = new RestRequest($"/v2/wallet/{id}", Method.GET);
            var res = await ExecuteRequest<SubAccountInfo>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<SubAccountInfo> UpdateSubAccount(string id, UpdateSubAccountRequest r)
        {
            var req = new RestRequest($"/v2/wallet/{id}/update", Method.POST);
            var res = await ExecuteRequest<SubAccountInfo>(req, r, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<SubAccountInfo> DeleteSubAccount(string id)
        {
            var req = new RestRequest($"/v2/wallet/{id}", Method.DELETE);
            var res = await ExecuteRequest<SubAccountInfo>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<TransferResponse> Transfer(TransferRequest r)
        {
            var req = new RestRequest($"/v2/transfers", Method.POST);
            var res = await ExecuteRequest<TransferResponse>(req, r, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<TransferResponse> GetTransfer(string transferId)
        {
            var req = new RestRequest("/v3/transfers/" + transferId, Method.GET, DataFormat.Json);
            var res = await ExecuteRequest<TransferResponse>(req,null,EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<TransferList> GetTransfers(string walletID, int limit = 100, int offset = 0)
        {
            var req = new RestRequest($"/v2/transfers/wallet:{walletID}", Method.GET, DataFormat.Json);
            req.AddQueryParameter("limit", limit.ToString());
            req.AddQueryParameter("offset", offset.ToString());
            var res = await ExecuteRequest<TransferList>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<TransferList> GetTransfers(int limit=100, int offset=0)
        {
            var req = new RestRequest("/v3/transfers", Method.GET, DataFormat.Json);
            req.AddQueryParameter("limit", limit.ToString());
            req.AddQueryParameter("offset", offset.ToString());
            var res = await ExecuteRequest<TransferList>(req,null,EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public Task<CreatePaymentMethodResponse> CreatePaymentMethodUsingProcessorToken(string plaidProcessorToken, string accountId, bool masquerade = false)
        {
            var req = new RestRequest($"/v2/paymentMethods", Method.POST);
            if (masquerade)
                req.AddQueryParameter("masqueradeAs", accountId);

            var r = new CreatePaymentMethodRequestV2
            {
                country = "US",
                paymentMethodType = "LOCAL_TRANSFER",
                plaidProcessorToken = plaidProcessorToken
            };
            return ExecuteRequest<CreatePaymentMethodResponse>(req, r, EndpointSecurityType.Signed);
        }

        protected async Task<T> ExecuteRequest<T>(IRestRequest req, object body, EndpointSecurityType endpointSecurity = EndpointSecurityType.None) where T : new()
        {
            if (body != null)
                req.AddJsonBody(body);

            if (endpointSecurity == EndpointSecurityType.Signed)
                SignRequest(req);
            if (endpointSecurity == EndpointSecurityType.ApiKey)
                req.AddHeader("X-Api-Key", apiKey);

            var res = await client.ExecuteTaskAsync<T>(req).ConfigureAwait(false);
            if (res.IsSuccessful)
                return res.Data;

            var err = client.Deserialize<ErrorResponse>(res);
            if (err.Data != null)
                throw new ApplicationException($"Type: {err.Data.Type}, Message: {err.Data.Message}");
            throw new ApplicationException($"[{res.StatusCode}][{res.StatusDescription}]");
        }

        private string Stringify(object obj)
        {
            if (obj == null)
                return "";
            return serializer.Serialize(obj);
        }

        #region RequestSignatures
        private void SignRequest(IRestRequest req)
        {
            string path = req.Resource;

            string tonce = TimeConverter.TimeToUnixMilliseconds(DateTime.UtcNow).ToString();
            req.AddQueryParameter("timestamp", tonce);
            var uri = client.BuildUri(req).ToString();
            var stringToSign = uri.ToString();

            var ms = new MemoryStream();
            var bytes = Encoding.UTF8.GetBytes(stringToSign);
            ms.Write(bytes, 0, bytes.Length);

            var bodyObj = req.Parameters.Where(x => x.Type == ParameterType.RequestBody).FirstOrDefault();
            if (bodyObj != null)
                if (bodyObj.Value is byte[])
                    //stringToSign += Encoding.UTF8.GetString((byte[])bodyObj.Value);
                    ms.Write((byte[])bodyObj.Value, 0, ((byte[])bodyObj.Value).Length);
                else
                {
                    bytes = Encoding.UTF8.GetBytes(serializer.Serialize(bodyObj));
                    ms.Write(bytes, 0, bytes.Length);
                    //stringToSign += serializer.Serialize(bodyObj);
                }

            //var sig = GetHMAC(stringToSign);
            var sig = GetHMAC(ms.ToArray());
            req.AddHeader("X-Api-Key", apiKey);
            req.AddHeader("X-Api-Signature", sig);
        }

        private string GetHMAC(string data)
        {
            byte[] key = Encoding.Default.GetBytes(apiSecret ?? "");
            using (var hmac = new HMACSHA256(key))
            {
                byte[] hashValue = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
                var hex = new StringBuilder(hashValue.Length * 2);
                foreach (var b in hashValue)
                    hex.AppendFormat("{0:x2}", b);
                return hex.ToString();
            }
        }

        private string GetHMAC(byte[] data)
        {
            byte[] key = Encoding.Default.GetBytes(apiSecret ?? "");
            using (var hmac = new HMACSHA256(key))
            {
                byte[] hashValue = hmac.ComputeHash(data);
                var hex = new StringBuilder(hashValue.Length * 2);
                foreach (var b in hashValue)
                    hex.AppendFormat("{0:x2}", b);
                return hex.ToString();
            }
        }
        #endregion
    }
}