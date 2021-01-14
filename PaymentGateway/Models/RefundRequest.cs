namespace PaymentGateway.Models
{
    public class RefundRequest
    {
        public int ChargeId { get; set; }
        public double Amount { get; set; }
    }
}