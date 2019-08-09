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
                var result = str.Replace("'", "''");
                return result;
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
