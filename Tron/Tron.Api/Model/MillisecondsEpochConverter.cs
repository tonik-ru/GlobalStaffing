using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Api.Model
{
    public class MillisecondsEpochConverter : DateTimeConverterBase
    {
        private static readonly DateTime _epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            writer.WriteRawValue(((DateTime)value - _epoch).TotalMilliseconds.ToString());
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            //WTF?!?!?
            //sometimes we get 1630965835967829500 as a timestamp
            //instead of 1630968834000
            if (reader.Value == null) { return null; }
            long ticks = (long)reader.Value;
            if (ticks > 1 * Math.Pow(10, 18))
                return _epoch.AddMilliseconds(ticks / Math.Pow(10, 60));
            else
                return _epoch.AddMilliseconds(ticks);
        }
    }
}
