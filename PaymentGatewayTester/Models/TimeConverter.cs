using System;

namespace PaymentGatewayTester.Model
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
