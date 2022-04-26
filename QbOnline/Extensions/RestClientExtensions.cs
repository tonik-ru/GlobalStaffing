using System;
using System.Net;
using RestSharp;

namespace QbOnline.Extensions
{
    public static class RestClientExtensions
    {
        public static IRestResponse ExecuteAndVerify(this IRestClient client, IRestRequest request)
        {
            IRestResponse response = null;
            try
            {
                response = client.Execute(request);
            }
            catch (System.Net.WebException e) 
            {
                var sr = new System.IO.StreamReader(e.Response.GetResponseStream());
                var inner = sr.ReadToEnd();

                throw new Exception(e.Message + " - " + inner);
            }

            if (response.Content.IsEmpty() ||
                (response.StatusCode != HttpStatusCode.OK && response.StatusCode != HttpStatusCode.Created))
            {
                if (String.IsNullOrEmpty (response.ErrorMessage))
                    throw new Exception(response.Content);
                else
                    throw new Exception(response.ErrorMessage);
            }
            return response;
        }


    }
}
