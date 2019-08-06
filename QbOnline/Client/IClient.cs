using QbOnline.Client.Configuration;

namespace QbOnline.Client
{
    public interface IClient
    {
        /// <summary>
        /// Returns URI of service which should be called in order to start authentication process. 
        /// You should use this URI when rendering login link.
        /// </summary>
        string GetLoginLinkUri(string state = null, string redirectUrlSuffix = "");

        /// <summary>
        /// State which was posted as additional parameter 
        /// to service and then received along with main answer.
        /// </summary>
        string State { get; }

        /// <summary>
        /// Client configuration object.
        /// </summary>
        IClientConfiguration Configuration { get; }
    }
}
