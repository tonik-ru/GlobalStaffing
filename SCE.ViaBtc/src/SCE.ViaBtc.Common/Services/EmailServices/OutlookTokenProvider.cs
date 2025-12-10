using Newtonsoft.Json.Linq;
using SCE.ViaBtc.Common.Models;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Services.EmailServices
{
    public class OutlookTokenProvider
    {
        private const string ClientId = "9e5f94bc-e8a4-4e73-b8be-63364c29d753";
        private const string Scopes = "https://outlook.office.com/IMAP.AccessAsUser.All https://outlook.office.com/POP.AccessAsUser.All https://outlook.office.com/SMTP.Send offline_access";

        private readonly object _authLock = new object();

        public string GetAccessToken(EmailConfig srv, Action saveConfig)
        {
            if (IsTokenValid(srv))
            {
                return srv.OAuthAccessToken;
            }

            lock (_authLock)
            {
                if (IsTokenValid(srv))
                {
                    return srv.OAuthAccessToken;
                }

                if (string.IsNullOrEmpty(srv.OAuthRefreshToken))
                {
                    throw new Exception("Absence of RefreshToken. It required to login via application and browser.");
                }

                return RefreshAccessToken(srv, saveConfig);
            }
        }

        private bool IsTokenValid(EmailConfig srv)
        {
            return !string.IsNullOrEmpty(srv.OAuthAccessToken) &&
                   srv.TokenExpiry > DateTime.UtcNow.AddMinutes(5);
        }

        private string RefreshAccessToken(EmailConfig srv, Action saveConfig)
        {
            using (var wc = new WebClient())
            {
                var values = new NameValueCollection
                {
                    { "client_id", ClientId },
                    { "grant_type", "refresh_token" },
                    { "refresh_token", srv.OAuthRefreshToken },
                    { "scope", Scopes }
                };

                try
                {
                    var responseBytes = wc.UploadValues("https://login.microsoftonline.com/common/oauth2/v2.0/token", "POST", values);

                    var responseString = Encoding.UTF8.GetString(responseBytes);

                    var json = JObject.Parse(responseString);

                    string newAccessToken = json["access_token"].ToString();
                    string newRefreshToken = json["refresh_token"]?.ToString();
                    int expiresIn = json["expires_in"]?.ToObject<int>() ?? 3600;

                    srv.OAuthAccessToken = newAccessToken;
                    srv.TokenExpiry = DateTime.UtcNow.AddSeconds(expiresIn);

                    if (!string.IsNullOrEmpty(newRefreshToken))
                    {
                        srv.OAuthRefreshToken = newRefreshToken;
                    }

                    saveConfig?.Invoke();

                    return newAccessToken;
                }
                catch (WebException ex)
                {
                    string errorResponse = "";

                    if (ex.Response != null)
                    {
                        using (var responseStream = ex.Response.GetResponseStream())
                        {
                            if (responseStream != null)
                            {
                                using (var reader = new System.IO.StreamReader(responseStream))
                                {
                                    errorResponse = reader.ReadToEnd();
                                }
                            }
                        }
                    }

                    if (string.IsNullOrEmpty(errorResponse))
                    {
                        errorResponse = ex.Message;
                    }

                    throw new Exception($"Error while getting Refresh token: {errorResponse}", ex);
                }
            }
        }
    }
}