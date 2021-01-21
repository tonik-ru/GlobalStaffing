namespace PaymentGatewayTester.Models
{
    public class CreateRefundRequest
    {
        public int ChargeId { get; set; }
        public double Amount { get; set; }
    }
}