using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using RestSharp;
using RestSharp.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RightSignatureApi
{
    public class JsonNetSerializer : IRestSerializer
    {
        private static IContractResolver contractResolver = new DefaultContractResolver() { NamingStrategy = new SnakeCaseNamingStrategy() };
        public string Serialize(object obj) =>
            JsonConvert.SerializeObject(obj, new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore,
            });

        public string Serialize(Parameter bodyParameter) =>
            JsonConvert.SerializeObject(bodyParameter.Value, new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore,
                ContractResolver = contractResolver
            });

        public T Deserialize<T>(IRestResponse response)
        {
            var sett = new JsonSerializerSettings
            {
                //NullValueHandling = NullValueHandling.Ignore,
                ContractResolver = contractResolver,
                Error = HandleDeserializationError
            };
            return JsonConvert.DeserializeObject<T>(response.Content, sett);
        }

        public string[] SupportedContentTypes { get; } =
        {
                "application/json", "text/json", "text/x-json", "text/javascript", "*+json"
        };

        public void HandleDeserializationError(object sender, ErrorEventArgs errorArgs)
        {
            var currentError = errorArgs.ErrorContext.Error.Message;
            errorArgs.ErrorContext.Handled = true;
        }

        public string ContentType { get; set; } = "application/json";

        public DataFormat DataFormat { get; } = DataFormat.Json;
    }
}