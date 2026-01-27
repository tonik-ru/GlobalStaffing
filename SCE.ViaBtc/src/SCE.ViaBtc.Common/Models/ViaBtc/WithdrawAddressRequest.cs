namespace SCE.ViaBtc.Common.Models.ViaBtc
{
    public class WithdrawAddressRequest
    {
        public string coin { get; set; } = "BTC";
        //public bool activeCoinEx { get; set; } = true;
        public string address_type { get; set; } = "chain";
        public string address { get; set; } = "";
        public string withdraw_address { get; set; }
        public string verify_type { get; set; } = "google_code";
        public string verify_code { get; set; }
        public string email_captcha { get; set; }
    }
}
