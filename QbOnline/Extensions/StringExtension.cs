namespace QbOnline.Extensions
{
    public static class StringExtension
    {
        public static bool IsEmpty(this string line)
        {
            return string.IsNullOrWhiteSpace(line);
        }
    }
}
