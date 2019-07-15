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
    }
}
