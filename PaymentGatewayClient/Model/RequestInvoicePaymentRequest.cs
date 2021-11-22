namespace PaymentGatewayClient.Model
{
    public class RequestInvoicePaymentRequest
    {
        public int InvoiceId { get; set; }
        public double AmountFiat { get; set; }
    }
}
