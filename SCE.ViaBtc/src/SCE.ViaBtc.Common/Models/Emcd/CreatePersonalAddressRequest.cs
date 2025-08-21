namespace SCE.ViaBtc.Common.Models.Emcd
{
    public class CreatePersonalAddressRequest
    {
        public string address { get; set; }
        public decimal min_payout { get; set; }
        public string network { get; set; }
        public string secret_key { get; set; }
        public string secret_value { get; set; }
        public int? old_id { get; set; }
    }
}