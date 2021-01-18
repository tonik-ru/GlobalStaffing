using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model.Converters
{
    public class AccountModelConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return (objectType == typeof(FieldValueResult));
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            var jo = JObject.Load(reader);
            var t = jo["fieldType"]?.Value<string>();
            if (t == "ADDRESS")
                return jo.ToObject<AddressFieldValueResult>();
            else if (t == "DOCUMENT")
                return jo.ToObject<DocumentFieldValueResult>();
            else if (t == "PAYMENT_METHOD")
                return jo.ToObject<StringFieldValueResult>();
            else if (jo["value"]?.Type == JTokenType.String)
                return jo.ToObject<StringFieldValueResult>();
            else
                return jo.ToObject<EmptyFieldValueResult>();
        }
    }
}