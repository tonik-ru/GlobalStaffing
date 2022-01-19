namespace PaymentGateway.Models.BBA.Payments
{
    public class CreateChargeResponse : BaseResponse
    {
        public int ChargeId { get; set; }
        public string ClientId { get; set; }
    }
}