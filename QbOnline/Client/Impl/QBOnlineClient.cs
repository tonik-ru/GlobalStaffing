#region using

using System;
using QbOnline.Client.Configuration;
using QbOnline.Client.Infrastructure;
using RestSharp;

#endregion

namespace QbOnline.Client.Impl
{
    public class QBOnlineClient : OAuth2Client
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="QBOnlineClient"/> class.
        /// </summary>
        /// <param name="factory">The factory.</param>
        /// <param name="configuration">The configuration.</param>
        public QBOnlineClient(IRequestFactory factory, IClientConfiguration configuration)
            : base(factory, configuration)
        {
        }

        /// <summary>
        /// Defines URI of service which issues access code.
        /// </summary>
        protected override Endpoint AccessCodeServiceEndpoint
        {
            get
            {
                return new Endpoint
                {
                    BaseUri = "https://appcenter.intuit.com",
                    Resource = "/connect/oauth2"
                };
            }
        }

        /// <summary>
        /// Defines URI of service which issues access token.
        /// </summary>
        protected override Endpoint AccessTokenServiceEndpoint
        {
            get
            {
                return new Endpoint
                {
                    BaseUri = "https://oauth.platform.intuit.com",
                    Resource = "/oauth2/v1/tokens/bearer"
                };
            }
        }

        /// <summary>
        /// Defines URI of service which allows to obtain information about user which is currently logged in.
        /// </summary>
        protected override Endpoint UserInfoServiceEndpoint
        {
            get
            {
                return new Endpoint
                {
#if TEST
                    //sandbox
                    BaseUri = "https://sandbox-accounts.platform.intuit.com",
#else                    
                    //production
                    //BaseUri = "https://accounts.platform.intuit.com",
                    BaseUri = "https://sandbox-accounts.platform.intuit.com",
#endif
                    Resource = "/v1/openid_connect/userinfo"
                };
            }
        }

        public override string GetLoginLinkUri(string state = null)
        {
            return base.GetLoginLinkUri(state ?? Guid.NewGuid().ToString("N"));
        }

        protected override void BeforeGetUserInfo(BeforeAfterRequestArgs args)
        {
            args.Client.Authenticator = null;
            args.Request.Parameters.Add(new Parameter
            {
                Name = "oauth2_access_token",
                Type = ParameterType.GetOrPost,
                Value = AccessToken
            });
        }
    }
}
