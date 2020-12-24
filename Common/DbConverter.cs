using System;

namespace Common
{
    public class DbConverter
    {
        public static string ConvertString(object DbField)
        {
            if (DbField == null || DbField == DBNull.Value)
                return "";
            else
                return Convert.ToString(DbField);
        }
    }
}
