using Org.BouncyCastle.Math;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tron.Net.Common
{
    public class AbiUtils
    {
        public static string EncodeAddress(object value)
        {
            var tmpStr = AddressUtils.ConvertAddressToEthFormat((string)value);
            var addr = new byte[32];
            if (tmpStr.StartsWith("0x"))
                tmpStr = tmpStr.Substring(2);
            var addrBytes = Utils.FromHexToByteArray(tmpStr);

            for (var i = 0; i < addr.Length; i++)
            {
                if (i < addr.Length - addrBytes.Length)
                    addr[i] = 0;
                else
                    addr[i] = addrBytes[i - (addr.Length - addrBytes.Length)];
            }
            return Utils.ToHexString(addr);
        }

        public static string EncodeInt256(object value)
        {
            var bi = BigInteger.ValueOf((long)value);
            var biBytes = bi.ToByteArrayUnsigned();
            var resBytes = new byte[32];
            for (var i = 0; i < resBytes.Length; i++)
            {
                if (i < resBytes.Length - biBytes.Length)
                    resBytes[i] = 0;
                else
                    resBytes[i] = biBytes[i - (resBytes.Length - biBytes.Length)];
            }
            return Utils.ToHexString(resBytes);
        }

        public static string Encode(params AbiParam[] ps)
        {
            var sbRes = new StringBuilder();
            foreach (var p in ps)
            {
                var enc = GetEncoder(p.Type);
                sbRes.Append(enc(p.Value));
            }
            return sbRes.ToString();
        }

        private static Func<object, string> GetEncoder(string paramType)
        {
            if (paramType == "address")
                return EncodeAddress;
            else if (paramType == "uint256")
                return EncodeInt256;
            throw new ApplicationException($"Unsupported param type: {paramType}");
        }
    }
}