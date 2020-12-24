using System;
using System.Collections;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Common.Services
{
    public class Encryptor
    {
        public static string Key
        {
            get
            {
                var chars = new ArrayList();

                string[] str = { "?", "F", "1", "i", "R", "s", "5", "t", "s", "H", "i", "8", "e", "L", "d", "@" };
                foreach (var t in str)
                {
                    double.TryParse(t, out double val);
                    if (val < 10)
                    {
                        chars.Add(t);
                    }
                }
                return string.Join("", ((string[])(chars.ToArray(typeof(string)))));
            }
        }

        public static string EncryptString128Bit(string vstrTextToBeEncrypted, string vstrEncryptionKey)
        {
            byte[] bytEncoded = null;
            byte[] bytIV = new byte[] { 121, 241, 10, 1, 132, 74, 11, 39, 255, 91, 45, 78, 14, 211, 22, 62 };
            MemoryStream objMemoryStream = new MemoryStream();
            if ((vstrTextToBeEncrypted == null))
            {
                vstrTextToBeEncrypted = "";
            }

            //    **********************************************************************
            //    ******  Strip any null character from string to be encrypted    ******
            //    **********************************************************************
            vstrTextToBeEncrypted = StripNullCharacters(vstrTextToBeEncrypted);
            //    **********************************************************************
            //    ******  Value must be within ASCII range (i.e., no DBCS chars)  ******
            //    **********************************************************************
            var bytValue = Encoding.ASCII.GetBytes(vstrTextToBeEncrypted.ToCharArray());
            var intLength = vstrEncryptionKey.Length;
            //    ********************************************************************
            //    ******   Encryption Key must be 256 bits long (32 bytes)      ******
            //    ******   If it is longer than 32 bytes it will be truncated.  ******
            //    ******   If it is shorter than 32 bytes it will be padded     ******
            //    ******   with upper-case Xs.                                  ****** 
            //    ********************************************************************
            if (intLength >= 32)
                vstrEncryptionKey = vstrEncryptionKey.Substring(0, 32);
            else
            {
                intLength = vstrEncryptionKey.Length;
                var intRemaining = 32 - intLength;
                vstrEncryptionKey = vstrEncryptionKey + new string('X', intRemaining);
            }

            var bytKey = Encoding.ASCII.GetBytes(vstrEncryptionKey.ToCharArray());
            var objRijndaelManaged = new RijndaelManaged();
            //    ***********************************************************************
            //    ******  Create the encryptor and write value to it after it is   ******
            //    ******  converted into a byte array                              ******
            //    ***********************************************************************
            try
            {
                var objCryptoStream = new CryptoStream(objMemoryStream, objRijndaelManaged.CreateEncryptor(bytKey, bytIV), CryptoStreamMode.Write);
                objCryptoStream.Write(bytValue, 0, bytValue.Length);
                objCryptoStream.FlushFinalBlock();
                bytEncoded = objMemoryStream.ToArray();
                objMemoryStream.Close();
                objCryptoStream.Close();
            }
            catch (System.Exception exc)
            {
                //ignore
            }
            //    ***********************************************************************
            //    ******   Return encryptes value (converted from  byte Array to   ******
            //    ******   a base64 string).  Base64 is MIME encoding)             ******
            //    ***********************************************************************
            return Convert.ToBase64String(bytEncoded);
        }

        public static string DecryptString128Bit(string vstrStringToBeDecrypted, string vstrDecryptionKey)
        {
            byte[] bytTemp = new byte[] { };
            byte[] bytIV = new byte[] { 121, 241, 10, 1, 132, 74, 11, 39, 255, 91, 45, 78, 14, 211, 22, 62 };
            RijndaelManaged objRijndaelManaged = new RijndaelManaged();
            string strReturnString = string.Empty;
            //    *****************************************************************
            //    ******   Convert base64 encrypted value to byte array      ******
            //    *****************************************************************
            var bytDataToBeDecrypted = Convert.FromBase64String(vstrStringToBeDecrypted);
            //    ********************************************************************
            //    ******   Encryption Key must be 256 bits long (32 bytes)      ******
            //    ******   If it is longer than 32 bytes it will be truncated.  ******
            //    ******   If it is shorter than 32 bytes it will be padded     ******
            //    ******   with upper-case Xs.                                  ****** 
            //    ********************************************************************
            var intLength = vstrDecryptionKey.Length;
            if (intLength >= 32)
            {
                vstrDecryptionKey = vstrDecryptionKey.Substring(0, 32);
            }
            else
            {
                intLength = vstrDecryptionKey.Length;
                var intRemaining = 32 - intLength;
                vstrDecryptionKey = vstrDecryptionKey + new string('X', intRemaining);
            }

            var bytDecryptionKey = Encoding.ASCII.GetBytes(vstrDecryptionKey.ToCharArray());
            Array.Resize(ref bytTemp, bytDataToBeDecrypted.Length);
            var objMemoryStream = new MemoryStream(bytDataToBeDecrypted);
            //    ***********************************************************************
            //    ******  Create the decryptor and write value to it after it is   ******
            //    ******  converted into a byte array                              ******
            //    ***********************************************************************
            try
            {
                var objCryptoStream = new CryptoStream(objMemoryStream, objRijndaelManaged.CreateDecryptor(bytDecryptionKey, bytIV), CryptoStreamMode.Read);
                objCryptoStream.Read(bytTemp, 0, bytTemp.Length);
                objCryptoStream.FlushFinalBlock();
                objMemoryStream.Close();
                objCryptoStream.Close();
            }
            catch (Exception exc)
            {
                // Dim sw As IO.StreamWriter = New IO.StreamWriter("c:\log\test.log")
                // sw.WriteLine(Now & " - Error decrypting " & vstrStringToBeDecrypted & "; " & vstrDecryptionKey)
                // sw.Close()
            }

            //    *****************************************
            //    ******   Return decypted value     ******
            //    *****************************************
            return StripNullCharacters(Encoding.ASCII.GetString(bytTemp));
        }

        public static string StripNullCharacters(string vstrStringWithNulls)
        {
            var intPosition = 1;
            var strStringWithOutNulls = vstrStringWithNulls;
            while (intPosition > 0)
            {
                intPosition = vstrStringWithNulls.IndexOf("\0", (intPosition - 1), StringComparison.Ordinal) + 1;
                if (intPosition > 0)
                {
                    strStringWithOutNulls = strStringWithOutNulls.Substring(0, intPosition - 1) +
                                            strStringWithOutNulls.Substring(strStringWithOutNulls.Length - (strStringWithOutNulls.Length - intPosition));
                }

                if (intPosition > strStringWithOutNulls.Length)
                {
                    break;
                }

            }

            return strStringWithOutNulls;
        }
    }
}