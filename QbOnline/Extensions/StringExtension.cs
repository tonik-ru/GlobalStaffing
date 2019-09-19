using System.Text;

namespace QbOnline.Extensions
{
    public static class StringExtension
    {
        public static bool IsEmpty(this string line)
        {
            return string.IsNullOrWhiteSpace(line);
        }

        public static string PrepareForSql(this string str)
        {
            if (!string.IsNullOrEmpty(str))
            {
                Encoding iso = Encoding.GetEncoding("ISO-8859-1");
                Encoding utf8 = Encoding.UTF8;
                byte[] utfBytes = utf8.GetBytes(str);
                byte[] isoBytes = Encoding.Convert(utf8, iso, utfBytes);
                return iso.GetString(isoBytes).Replace("'", "''");
            }
            return null;
        }

        public static string Truncate(this string str, int maxLength)
        {
            if (!string.IsNullOrEmpty(str) && str.Length > maxLength)
            {
                str = str.Substring(0, maxLength).Trim();
            }
            return str;
        }
    }
}
