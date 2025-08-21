namespace SCE.ViaBtc.Common.Models.Emcd
{
    public class MinorUpdatePersonalAddressRequest
    {
        public int? old_id { get; set; }
        public bool is_disabled { get; set; }
        public decimal min_payout { get; set; }
        public string network { get; set; }
    }
}