using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicApi.Model
{
    public static class DictionaryHelper
    {
        public static Dictionary<string, object> AddIfNotEmpty(this Dictionary<string, object> dict, string key, object value)
        {
            if (value != null)
                dict.Add(key, value);
            return dict;
        }
    }
}