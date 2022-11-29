namespace PaymentGateway.Models.BBA.Payments
{
    public class CreateSettleResponse : BaseResponse
    {
        public string SettleResponse { get; set; }
        public string TrackUrl { get; set; }
        public bool SmsNeeded { get; set; }
        public bool Card2faNeeded { get; set; }
        public string Authorization3dsUrl { get; set; }
    }
}