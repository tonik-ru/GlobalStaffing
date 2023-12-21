using RestSharp;
using RestSharp.Serializers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;

namespace Nicehash.Client
{
    public partial class ApiClient
    {
        partial void InterceptRequest(IRestRequest request)
        {
            //var apiKey = request.Parameters.FirstOrDefault(x => x.Name == "X-API-Key");
            var apiKey = Configuration.GetApiKeyWithPrefix("X-API-Key");

            string encodedPath = GetPath(request);
            string query = GetQuery(request);
            string utcNow = $"{UtcNow()}";
            string nonce = Guid.NewGuid().ToString();
            request.AddHeader("X-Time", $"{UtcNow()}");
            request.AddHeader("X-Nonce", nonce);
            request.AddHeader("X-Organization-Id", Configuration.GetApiKeyWithPrefix("orgId"));
            request.AddHeader("X-Request-Id", Guid.NewGuid().ToString());

            if (apiKey != null)
            {
                var segments = new List<string>();
                segments.Add(Configuration.GetApiKeyWithPrefix("apiKey"));
                segments.Add(utcNow);
                segments.Add(nonce);
                segments.Add(null);
                segments.Add(Configuration.GetApiKeyWithPrefix("orgId"));
                segments.Add(null);
                segments.Add($"{request.Method}");
                segments.Add(encodedPath);
                segments.Add(query);

                var serializer = request.JsonSerializer;

                var bodyObj = request.Parameters.Where(x => x.Type == ParameterType.RequestBody).FirstOrDefault();
                if (bodyObj != null)
                    if (bodyObj.Value is byte[])
                        segments.Add(Encoding.UTF8.GetString((byte[])bodyObj.Value));
                    else
                        segments.Add(serializer.Serialize(bodyObj));


                string apiSecret = Configuration.GetApiKeyWithPrefix("apiSecret");
                string rawStr = JoinSegments(segments);
                string digest = CalcHMACSHA256Hash(rawStr, apiSecret);

                request.AddHeader("X-Auth", $"{apiKey}:{digest}");
            }
        }

        private string JoinSegments(List<string> segments)
        {
            var sb = new StringBuilder();
            bool first = true;
            foreach (var segment in segments)
            {
                if (!first)
                    sb.Append("\x00");
                else
                    first = false;

                if (segment != null)
                    sb.Append(segment);
            }
            return sb.ToString();
        }

        private string CalcHMACSHA256Hash(string plaintext, string salt)
        {
            string result = "";
            var enc = Encoding.Default;
            byte[]
            baText2BeHashed = enc.GetBytes(plaintext),
            baSalt = enc.GetBytes(salt);
            System.Security.Cryptography.HMACSHA256 hasher = new System.Security.Cryptography.HMACSHA256(baSalt);
            byte[] baHashedText = hasher.ComputeHash(baText2BeHashed);
            result = string.Join("", baHashedText.ToList().Select(b => b.ToString("x2")).ToArray());
            return result;
        }

        private string GetPath(IRestRequest request)
        {
            return RestClient.BuildUri(request).AbsolutePath;
        }

        private string GetQuery(IRestRequest request)
        {
            var arrSplit = RestClient.BuildUri(request).Query.Split('?');

            if (arrSplit.Length == 1)
                return null;
            else
                return arrSplit[1];
        }

        protected long UtcNow()
        {
            //return 1703070516490;
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds;
        }
    }
}