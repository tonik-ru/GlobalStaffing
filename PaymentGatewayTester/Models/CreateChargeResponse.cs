namespace PaymentGatewayTester.Models
{
    public class CreateChargeResponse : BaseResponse
    {
        public int ChargeId { get; set; }
        public string ClientId { get; set; }
    }
}