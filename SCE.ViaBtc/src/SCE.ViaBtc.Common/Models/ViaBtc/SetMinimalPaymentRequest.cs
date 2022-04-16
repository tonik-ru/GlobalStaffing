namespace SCE.ViaBtc.Common.Models.ViaBtc
{
    public class SetMinimalPaymentRequest
    {
        public string coin { get; set; } = "BTC";
        public string minimal_payment { get; set; }
    }
}
