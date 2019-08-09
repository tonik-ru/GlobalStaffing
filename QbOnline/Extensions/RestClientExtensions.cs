using System;
using System.Net;
using RestSharp;

namespace QbOnline.Extensions
{
    public static class RestClientExtensions
    {
        public static IRestResponse ExecuteAndVerify(this IRestClient client, IRestRequest request)
        {
            client.Proxy = QbMain.InitializeProxy();
            var response = client.Execute(request);
            if (response.Content.IsEmpty() ||
                (response.StatusCode != HttpStatusCode.OK && response.StatusCode != HttpStatusCode.Created))
            {
                //throw new UnexpectedResponseException(response.Content);
                throw new Exception(response.Content);
            }
            return response;
        }


    }
}
