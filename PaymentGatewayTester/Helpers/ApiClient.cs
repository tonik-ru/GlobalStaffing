using PaymentGatewayTester.Models;
using RestSharp;
using RestSharp.Serialization;
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using PaymentGatewayTester.Model;

namespace PaymentGatewayTester.Helpers
{
    public class ApiClient
    {
        private IRestClient client;
        Func<IRestSerializer> serializerFactory;
        private string apiKey;
        private string apiSecret;

        public ApiClient(string baseUrl, string apiKey, string apiSecret)
        {
            this.apiKey = apiKey;
            this.apiSecret = apiSecret;
            serializerFactory = () => new JsonNetSerializer();
            client = new RestClient(baseUrl)
                .UseSerializer(serializerFactory);
        }

        public async Task<CreateChargeResponse> CreateCharge(object r)
        {
            var req = new RestRequest($"/api/Payment/CreateCharge", Method.POST);
            var res = await ExecuteRequest<CreateChargeResponse>(req, r, EndpointSecurityType.Signed);
            return res;
        }

        public async Task<CreateChargeResponse> SettleCharge(object r)
        {
            var req = new RestRequest($"/api/Payment/SettleCharge", Method.POST);
            var res = await ExecuteRequest<CreateChargeResponse>(req, r, EndpointSecurityType.Signed);
            return res;
        }

        public async Task<CreateRefundResponse> CreateRefund(object r)
        {
            var req = new RestRequest($"/api/Payment/CreateRefund", Method.POST);
            var res = await ExecuteRequest<CreateRefundResponse>(req, r, EndpointSecurityType.Signed);
            return res;
        }

        public async Task<SetDataResponse> SetDataRequest(object r)
        {
            var req = new RestRequest($"/api/Payment/SetData", Method.POST);
            var res = await ExecuteRequest<SetDataResponse>(req, r, EndpointSecurityType.Signed);
            return res;
        }
        public async Task<GetDataResponse> GetDataRequest(object r)
        {
            var req = new RestRequest($"/api/Payment/GetData", Method.POST);
            var res = await ExecuteRequest<GetDataResponse>(req, r, EndpointSecurityType.Signed);
            return res;
        }

        protected async Task<T> ExecuteRequest<T>(IRestRequest req, object body, EndpointSecurityType endpointSecurity = EndpointSecurityType.None) where T : new()
        {
            if (body != null)
                req.AddJsonBody(body);

            if (endpointSecurity == EndpointSecurityType.Signed)
                SignRequest(req);
            if (endpointSecurity == EndpointSecurityType.ApiKey)
                req.AddHeader("X-API-KEY", apiKey);

            var res = await client.ExecuteAsync<T>(req);
            if (res.IsSuccessful)
                return res.Data;

            var err = client.Deserialize<BaseResponse>(res);
            if (err.Data != null)
                throw new ApplicationException($"Message: {err.Data.ErrorMessage}");
            throw new ApplicationException($"[{res.StatusCode}][{res.StatusDescription}]");
        }

        private string Stringify(object obj)
        {
            if (obj == null)
                return "";
            return serializerFactory().Serialize(obj);
        }

        #region RequestSignatures
        private void SignRequest(IRestRequest req)
        {
            string path = req.Resource;

            string tonce = TimeConverter.TimeToUnixMilliseconds(DateTime.UtcNow).ToString();
            req.AddQueryParameter("timestamp", tonce);
            var stringToSign = client.BuildUri(req).PathAndQuery;

            var ms = new MemoryStream();
            var bytes = Encoding.UTF8.GetBytes(stringToSign);
            ms.Write(bytes, 0, bytes.Length);

            var bodyObj = req.Parameters.Where(x => x.Type == ParameterType.RequestBody).FirstOrDefault();
            if (bodyObj != null)
                if (bodyObj.Value is byte[])
                    ms.Write((byte[])bodyObj.Value, 0, ((byte[])bodyObj.Value).Length);
                else
                {
                    bytes = Encoding.UTF8.GetBytes(serializerFactory().Serialize(bodyObj));
                    ms.Write(bytes, 0, bytes.Length);
                }

            var sig = GetHMAC(ms.ToArray());
            req.AddHeader("X-API-KEY", apiKey);
            req.AddHeader("X-API-SIGNATURE", sig);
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
