namespace PaymentGateway.Models.BBA.Payments
{
    public class CreateSettleResponse : BaseResponse
    {
        public string SettleResponse { get; set; }
        public bool AuthCodesRequested { get; set; }
        public string TrackUrl { get; set; }
    }
}