using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PaymentGatewayClient.Model
{
    public class TimeConverter
    {
        public static long TimeToUnixMilliseconds(DateTime time)
        {
            return (long)(time - new DateTime(1970, 1, 1)).TotalMilliseconds;
        }

        public static DateTime UnixTimeMillisecondsToDate(long unixTime)
        {
            return new DateTime(1970, 1, 1).AddMilliseconds(unixTime);
        }
    }
}
