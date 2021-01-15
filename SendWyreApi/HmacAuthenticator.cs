using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using RestSharp;
using RestSharp.Authenticators;
using RestSharp.Serialization.Json;

namespace SendWyreApi
{
    internal class HmacAuthenticator : IAuthenticator
    {
        private string accessKey;
        private byte[] secretKey;
        private string auth;

        private const string HDR_AK = "X-Api-Key";
        private const string FLD_TS = "timestamp";
        private const string HDR_SI = "X-Api-Signature";
        private const string HDR_AUTH = "Authorization";
        //private DateTime ut = new DateTime(1970, 1, 1);

        public HmacAuthenticator(string accessKey, string secretKey, string username=null, string password=null)
        {
            this.accessKey = accessKey;
            this.secretKey = System.Text.Encoding.UTF8.GetBytes(secretKey);
            if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
                auth = "Basic " + Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes($"{username}:{password}"));
        }

        public void Authenticate(IRestClient client, IRestRequest request)
        {
            request.Parameters.RemoveAll((x) => x.Type == ParameterType.HttpHeader && x.Name == HDR_AK);
            request.Parameters.RemoveAll((x) => x.Type == ParameterType.QueryString && x.Name == FLD_TS);
            request.Parameters.RemoveAll((x) => x.Type == ParameterType.HttpHeader && x.Name == HDR_SI);
            var ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
            request.AddQueryParameter(FLD_TS, ts);
            request.AddHeader(HDR_AK, accessKey);
            //var ts = ((long)Math.Floor((DateTime.UtcNow - ut).TotalMilliseconds)).ToString();
            var url = client.BaseUrl + request.Resource.Substring(1);

            var prms = string.Join("&", request.Parameters.Where(p => p.Type == ParameterType.QueryString || p.Type == ParameterType.QueryStringWithoutEncode).Select(p => p.Name + "=" + p.Value));
            if (prms.Length > 0) url += "?" + prms;

            var method = request.Method.ToString();
            var path = request.Resource.Split('?')[0];
            string content = "";
            if (method == "POST")
            {
                Parameter p = request.Parameters.Find((x) => x.Name == "");
                JsonSerializer ser = new JsonSerializer();
                if (p != null) content = ser.Serialize(p.Value);
            }
            byte[] sign;
            using (var signer = new HMACSHA256(secretKey))
            {
                sign = signer.ComputeHash(System.Text.Encoding.UTF8.GetBytes(url + content));
            }
            var hdr = string.Join("", sign.Select((x) => x.ToString("X2")));

            request.AddHeader(HDR_SI, hdr);
            if (!string.IsNullOrEmpty(auth)) request.AddHeader(HDR_AUTH, auth);
        }
    }
}