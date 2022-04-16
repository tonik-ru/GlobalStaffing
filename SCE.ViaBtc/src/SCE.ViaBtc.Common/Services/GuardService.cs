using OtpNet;

namespace SCE.ViaBtc.Common.Services
{
    class GuardService
    {
        public static string ComputeCode(string secretKey)
        {
            var totp = new Totp(Base32Encoding.ToBytes(secretKey));
            return totp.ComputeTotp();
        }
    }
}
