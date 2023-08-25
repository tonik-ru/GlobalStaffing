#region using

using PaymentGateway.Biz;
using PaymentGateway.Biz.Services;
using PaymentGateway.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.Remoting.Contexts;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;
using System.Web.Http.Filters;
using System.Web.Http.Results;
using static GlobalStaffing.DangerScore;

#endregion


namespace PaymentGateway.Controllers.Auth
{
    public class HMACAuthenticationAttribute : Attribute, IAuthenticationFilter
    {
        private readonly UInt64 requestMaxAgeInSeconds = 300;  //5 mins
        private readonly string authenticationScheme = "hmacauth";
        private IUserService userService;

        public HMACAuthenticationAttribute()
        {
            this.userService = ServiceLocator.GetUserService();
        }

        private string GetIP(bool CheckForward = false)
        {
            string ip = HttpContext.Current.Request.ServerVariables["HTTP_CF_CONNECTING_IP"];
            if (CheckForward && string.IsNullOrEmpty(ip))
            {
                ip = HttpContext.Current.Request.ServerVariables["HTTP_X_FORWARDED_FOR"];
            }

            if (string.IsNullOrEmpty(ip))
            {
                ip = HttpContext.Current.Request.ServerVariables["REMOTE_ADDR"];
            }
            else
            { // Using X-Forwarded-For last address
                ip = ip.Split(',')
                    .Last()
                    .Trim();
            }

            return ip;
        }

        public async Task AuthenticateAsync(HttpAuthenticationContext context, CancellationToken cancellationToken)
        {
            try
            {
                var req = context.Request;
                string apiKey = GetRequestAuthHeaderValue(req, "X-API-KEY");

                if (string.IsNullOrEmpty(apiKey))
                {
                    context.ErrorResult = new AuthenticationFailureResult("X-API-KEY header is missing", context.Request);
                    return;
                }

                string signature = GetRequestAuthHeaderValue(req, "X-API-SIGNATURE");
                if (string.IsNullOrEmpty(signature))
                {
                    context.ErrorResult = new AuthenticationFailureResult("Signature is missing", context.Request);
                    return;
                }

                var userInfo = userService.GetUserByApiKey(apiKey, req.RequestUri.Segments[3], GetIP(false));
                if (!string.IsNullOrEmpty(userInfo.ErrorMsg))
                {
                    context.ErrorResult = new AuthenticationFailureResult(userInfo.ErrorMsg, context.Request);
                    return;
                }

                var isValid = await IsValidRequest(req, userInfo.ApiSecret);
                if (!isValid)
                {
                    context.ErrorResult = new AuthenticationFailureResult("Incorrect signature", context.Request);
                    return;
                }

                var identity = new GenericIdentity(userInfo.Name);
                identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, userInfo.Id.ToString()));
                identity.AddClaim(new Claim("Wallet", userInfo.Wallet));
                identity.AddClaim(new Claim("Coin", userInfo.Coin ?? ""));
                identity.AddClaim(new Claim("FiatCode", userInfo.FiatCode ?? ""));
                identity.AddClaim(new Claim("WyreAccount", userInfo.WyreAccount ?? ""));
                identity.AddClaim(new Claim("ThemeUrl", userInfo.ThemeUrl ?? ""));

                var cp = new GenericPrincipal(identity, null);
                context.Principal = cp;
            }
            catch (Exception e)
            {
                var id = Guid.NewGuid().ToString();
                FileLogger.ReportToLog(id, "AuthenticateAsync", e);
                throw new Exception($"Internal Server Error. Error ID - {id}");
            }
        }

        public Task ChallengeAsync(HttpAuthenticationChallengeContext context, CancellationToken cancellationToken)
        {
            context.Result = new ResultWithChallenge(context.Result);
            return Task.FromResult(0);
        }

        public bool AllowMultiple
        {
            get { return false; }
        }

        private string GetRequestAuthHeaderValue(HttpRequestMessage req, string name)
        {
            if (req.Headers.Contains(name))
                return req.Headers.GetValues(name).First();
            else
                return null;
            //return req.GetQueryNameValuePairs().Where(x => string.Compare(x.Key, name, true) == 0).Select(x => x.Value).FirstOrDefault();
        }

        private async Task<bool> IsValidRequest(HttpRequestMessage req, string apiSecret)
        {
            string requestUri = HttpUtility.UrlEncode(req.RequestUri.AbsoluteUri.ToLower());
            string requestHttpMethod = req.Method.Method;

            string signature = GetRequestAuthHeaderValue(req, "X-API-SIGNATURE");

            string nonce = req.GetQueryNameValuePairs().Where(x => string.Compare(x.Key, "nonce", true) == 0).Select(x => x.Value).FirstOrDefault();
            string query = req.RequestUri.PathAndQuery;

            var stringToSign = query;
            if (req.Content != null)
                stringToSign += await req.Content.ReadAsStringAsync();

            //if (isReplayRequest(nonce, requestTimeStamp))
            //{
            //    return false;
            //}

            var secretKeyBytes = Encoding.Default.GetBytes(apiSecret);

            byte[] buffer = Encoding.UTF8.GetBytes(stringToSign);

            using (var hmac = new HMACSHA256(secretKeyBytes))
            {
                byte[] signatureBytes = hmac.ComputeHash(buffer);

                var sbSignature = new StringBuilder(signatureBytes.Length * 2);
                foreach (var b in signatureBytes)
                    sbSignature.AppendFormat("{0:x2}", b);

                return string.Equals(signature, sbSignature.ToString(), StringComparison.OrdinalIgnoreCase);
            }
        }

        private bool IsReplayRequest(string nonce, string requestTimeStamp)
        {
            if (System.Runtime.Caching.MemoryCache.Default.Contains(nonce))
            {
                return true;
            }

            DateTime epochStart = new DateTime(1970, 01, 01, 0, 0, 0, 0, DateTimeKind.Utc);
            TimeSpan currentTs = DateTime.UtcNow - epochStart;

            var serverTotalSeconds = Convert.ToUInt64(currentTs.TotalSeconds);
            var requestTotalSeconds = Convert.ToUInt64(requestTimeStamp);

            //if ((serverTotalSeconds - requestTotalSeconds) > requestMaxAgeInSeconds)
            //{
            //    return true;
            //}

            System.Runtime.Caching.MemoryCache.Default.Add(nonce, requestTimeStamp, DateTimeOffset.UtcNow.AddSeconds(requestMaxAgeInSeconds));

            return false;
        }
    }


    public class ResultWithChallenge : IHttpActionResult
    {
        private readonly string authenticationScheme = "hmacauth";
        private readonly IHttpActionResult next;

        public ResultWithChallenge(IHttpActionResult next)
        {
            this.next = next;
        }

        public async Task<HttpResponseMessage> ExecuteAsync(CancellationToken cancellationToken)
        {
            var response = await next.ExecuteAsync(cancellationToken).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                response.Headers.WwwAuthenticate.Add(new AuthenticationHeaderValue(authenticationScheme));
            }

            return response;
        }
    }
}