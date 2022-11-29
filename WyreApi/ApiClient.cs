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

        public string AccountId { get; set; }
        public string MasqueradeAs { get; set; }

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

        public Task<List<string>> GetSupportedCountries()
        {
            var req = new RestRequest($"/v3/widget/supportedCountries", Method.GET);
            return ExecuteRequest<List<string>>(req, null, EndpointSecurityType.Signed);
        }

        public async Task<AccountInfo> GetAccount(string accountId)
        {
            var req = new RestRequest($"/v3/accounts/{accountId}?masqueradeAs={accountId}", Method.GET);
            if (!string.IsNullOrEmpty(MasqueradeAs))
                req.AddQueryParameter("masqueradeAs", MasqueradeAs);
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

        public async Task<AccountInfo> UpdateAccount(string accountId, CreateAccountRequest reqDto)
        {
            var req = new RestRequest($"/v3/accounts/{accountId}", Method.POST);
            if (!string.IsNullOrEmpty(MasqueradeAs))
                req.AddQueryParameter("masqueradeAs", MasqueradeAs);
            var r1 = new { profileFields = reqDto.ProfileFields };
            var res = await ExecuteRequest<AccountInfo>(req, r1, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<CreateApiKeyResponse> CreateApiKey()
        {
            var req = new RestRequest($"/v2/apiKeys", Method.POST);
            if (!string.IsNullOrEmpty(MasqueradeAs))
                req.AddQueryParameter("masqueradeAs", MasqueradeAs);
            var res = await ExecuteRequest<CreateApiKeyResponse>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<object> UploadDocument(string accountId, string fieldId, string filePath, string contentType)
        {
            byte[] bytes = System.IO.File.ReadAllBytes(filePath);
            var req = new RestRequest($"/v3/accounts/{accountId}/{fieldId}", Method.POST);
            if (!string.IsNullOrEmpty(MasqueradeAs))
                req.AddQueryParameter("masqueradeAs", MasqueradeAs);
            req.AddParameter(contentType, bytes, ParameterType.RequestBody);
            return await ExecuteRequest<object>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
        }

        public async Task<object> CreatePaymentMethod(string accountId, string publicToken)
        {
            var req = new RestRequest($"/v2/paymentMethods", Method.POST);
            if (!string.IsNullOrEmpty(MasqueradeAs))
                req.AddQueryParameter("masqueradeAs", MasqueradeAs);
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

        public Task<AuthorizeCardChargeResponse> AuthorizeCardCharge(AuthorizeCardChargeRequest r)
        {
            var req = new RestRequest($"/v3/debitcard/authorize/partner", Method.POST);
            return ExecuteRequest<AuthorizeCardChargeResponse>(req, r, EndpointSecurityType.Signed);
        }

        public async Task<WalletInfo> CreateWallet(CreateWalletRequest r)
        {
            var req = new RestRequest($"/v2/wallets", Method.POST);
            var res = await ExecuteRequest<WalletInfo>(req, r, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public Task<ListWalletsResponse> ListWallets(int limit = 100, int offset = 0)
        {
            var req = new RestRequest($"/v2/wallets", Method.GET, DataFormat.Json);
            req.AddQueryParameter("limit", limit.ToString());
            req.AddQueryParameter("offset", offset.ToString());
            return ExecuteRequest<ListWalletsResponse>(req, null, EndpointSecurityType.Signed);
        }

        public async Task<WalletInfo> GetWallet(string id)
        {
            var req = new RestRequest($"/v2/wallet/{id}", Method.GET);
            var res = await ExecuteRequest<WalletInfo>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<WalletInfo> UpdateWallet(string id, UpdateWalletRequest r)
        {
            var req = new RestRequest($"/v2/wallet/{id}/update", Method.POST);
            var res = await ExecuteRequest<WalletInfo>(req, r, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<WalletInfo> DeleteWallet(string id)
        {
            var req = new RestRequest($"/v2/wallet/{id}", Method.DELETE);
            var res = await ExecuteRequest<WalletInfo>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<TransferResponse> Transfer(TransferRequest r)
        {
            var req = new RestRequest($"/v2/transfers", Method.POST);
            if (!string.IsNullOrEmpty(MasqueradeAs))
                req.AddQueryParameter("masqueradeAs", MasqueradeAs);
            var res = await ExecuteRequest<TransferResponse>(req, r, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<TransferResponse> GetTransfer(string transferId)
        {
            var req = new RestRequest("/v3/transfers/" + transferId, Method.GET, DataFormat.Json);
            var res = await ExecuteRequest<TransferResponse>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<TransferResponse> GetTransferByCustomId(string clientId)
        {
            var req = new RestRequest("/v2/transfer", Method.GET, DataFormat.Json);
            req.AddQueryParameter("customId", clientId);
            var res = await ExecuteRequest<TransferResponse>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<ListTransfersResponse> ListTransfersForWallet(string walletId, int limit = 100, int offset = 0)
        {
            var req = new RestRequest($"/v2/transfers/wallet:{walletId}", Method.GET, DataFormat.Json);
            req.AddQueryParameter("limit", limit.ToString());
            req.AddQueryParameter("offset", offset.ToString());

            var res = await ExecuteRequest<ListTransfersResponse>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<ListTransfersResponse> ListTransfers(int limit = 100, int offset = 0)
        {
            var req = new RestRequest($"/v3/transfers", Method.GET, DataFormat.Json);
            req.AddQueryParameter("limit", limit.ToString());
            req.AddQueryParameter("offset", offset.ToString());

            var res = await ExecuteRequest<ListTransfersResponse>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public Task<CreatePaymentMethodResponse> CreatePaymentMethodUsingProcessorToken(string plaidProcessorToken, string accountId)
        {
            var req = new RestRequest($"/v2/paymentMethods", Method.POST);
            if (!string.IsNullOrEmpty(MasqueradeAs))
                req.AddQueryParameter("masqueradeAs", MasqueradeAs);

            var r = new CreatePaymentMethodRequestV2
            {
                country = "US",
                paymentMethodType = "LOCAL_TRANSFER",
                plaidProcessorToken = plaidProcessorToken
            };
            return ExecuteRequest<CreatePaymentMethodResponse>(req, r, EndpointSecurityType.Signed);
        }

        public async Task<ListPaymentMethodsResponse> ListPaymentMethods()
        {
            var req = new RestRequest($"/v2/paymentMethods", Method.GET);
            if (!string.IsNullOrEmpty(MasqueradeAs))
                req.AddQueryParameter("masqueradeAs", MasqueradeAs);

            var res = await ExecuteRequest<ListPaymentMethodsResponse>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public async Task<ListTransfersResponse> ListTransfersForAccount(string accountId, int limit = 100, int offset = 0)
        {
            var req = new RestRequest($"/v2/transfers/account:{accountId}", Method.GET, DataFormat.Json);
            req.AddQueryParameter("limit", limit.ToString());
            req.AddQueryParameter("offset", offset.ToString());

            var res = await ExecuteRequest<ListTransfersResponse>(req, null, EndpointSecurityType.Signed).ConfigureAwait(false);
            return res;
        }

        public Task<UserInfo> CreateUser(CreateUserRequest r)
        {
            var req = new RestRequest($"/v3/users", Method.POST);
            return ExecuteRequest<UserInfo>(req, r, EndpointSecurityType.Signed);
        }

        public Task<UserInfo> UpdateUser(string userId, CreateUserRequest r)
        {
            var req = new RestRequest($"/v3/users/{userId}", Method.POST);
            return ExecuteRequest<UserInfo>(req, r, EndpointSecurityType.Signed);
        }

        public Task<UserInfo> GetUser(string userId)
        {
            var req = new RestRequest($"/v3/users/{userId}", Method.GET);
            return ExecuteRequest<UserInfo>(req, null, EndpointSecurityType.Signed);
        }

        public Task ConfirmTransfer(string transferId)
        {
            var req = new RestRequest($"/v3/transfers/{transferId}/confirm", Method.POST);
            return ExecuteRequest<object>(req, null, EndpointSecurityType.Signed);
        }

        public Task<AuthorizationResponse> GetAuthorization(string orderId)
        {
            var req = new RestRequest($"/v3/debitcard/authorization/{orderId}", Method.GET);
            return ExecuteRequest<AuthorizationResponse>(req, null, EndpointSecurityType.Signed);
        }


        protected async Task<T> ExecuteRequest<T>(IRestRequest req, object body, EndpointSecurityType endpointSecurity = EndpointSecurityType.None) where T : new()
        {
            if (body != null)
                req.AddJsonBody(body);

            AddMasquerade(req);

            if (endpointSecurity == EndpointSecurityType.Signed)
                SignRequest(req);
            if (endpointSecurity == EndpointSecurityType.ApiKey)
                req.AddHeader("X-Api-Key", apiKey);

            var res = await client.ExecuteTaskAsync<T>(req).ConfigureAwait(false);
            if (res.IsSuccessful)
                return res.Data;

            var err = client.Deserialize<ErrorResponse>(res);
            if (err.Data != null)
                throw new ApplicationException($"Type: {err.Data.Type}, Message: {err.Data.Message}, ExceptionID: {err.Data.ExceptionId}");
            throw new ApplicationException($"[{res.StatusCode}][{res.StatusDescription}] {res.Content}");
        }

        #region Backward compatibility for GS
        //public Task<WalletInfo> CreateSubAccount(CreateWalletRequest r)
        //{
        //    return CreateWallet(r);
        //}

        //public Task<WalletInfo> GetSubAccount(string id)
        //{
        //    return GetWallet(id);
        //}

        //public Task<ListTransfersResponse> GetTransfers(string walletID, int limit = 100, int offset = 0)
        //{
        //    return ListTransfersForWallet(walletID, limit, offset);
        //}
        #endregion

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

        private void AddMasquerade(IRestRequest req)
        {
            if(!string.IsNullOrEmpty(AccountId))
                req.AddQueryParameter("masqueradeAs", AccountId);
        }
        #endregion
    }
}