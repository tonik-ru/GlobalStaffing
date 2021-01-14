namespace Common.Extensions
{
    public static class StringExtensions
    {
        public static string GetLast(this string source, int tailLength)
        {
            return tailLength >= source.Length ? source : source.Substring(source.Length - tailLength);
        }

        public static string GetFirst(this string source, int length)
        {
            return !string.IsNullOrWhiteSpace(source) && source.Length >= length
                ? source.Substring(0, length)
                : source;
        }
    }
}
