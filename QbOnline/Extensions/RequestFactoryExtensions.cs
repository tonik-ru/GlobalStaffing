#region using

using System;
using QbOnline.Client;
using QbOnline.Client.Infrastructure;
using RestSharp;

#endregion

namespace QbOnline.Extensions
{
    public static class RequestFactoryExtensions
    {
        public static IRestClient CreateClient(this IRequestFactory factory, Endpoint endpoint)
        {
            var client = factory.CreateClient();
            client.BaseUrl = new Uri(endpoint.BaseUri);
            client.Timeout = 10000;
            return client;
        }

        public static IRestRequest CreateRequest(this IRequestFactory factory, Endpoint endpoint)
        {
            return CreateRequest(factory, endpoint, Method.GET);
        }

        public static IRestRequest CreateRequest(this IRequestFactory factory, Endpoint endpoint, Method method)
        {
            var request = factory.CreateRequest();
            request.Resource = endpoint.Resource;
            request.Method = method;
            return request;
        }
    }
}
