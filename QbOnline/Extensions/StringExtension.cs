using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
