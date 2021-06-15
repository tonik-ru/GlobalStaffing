using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Net.Common
{
    public class AddressUtils
    {
        public static string ConvertAddressToEthFormat(string address)
        {
            return Utils.ToHexString(Base58.Decode(address)).Substring(2).Substring(0, 40);
        }
        public static string ConvertAddressTo42(string address)
        {
            return Base58.Decode(address).ToHexString().Substring(0, 42);
        }
    }
}