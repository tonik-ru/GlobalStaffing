namespace PaymentGateway.Biz.Model
{
    public class UserInfo
    {
        public int Id { get; set; }
        public string ApiKey { get; set; }
        public string ApiSecret { get; set; }
        public string Name { get; set; }
        public string Wallet { get; set; }
        public string Coin { get; set; }
        public string FiatCode { get; set; }
        public string ErrorMsg { get; set; }

        public string WyreAccount { get; set; }
        public string ThemeUrl { get; set; }
        public string IpAddress { get; set; }
    }
}