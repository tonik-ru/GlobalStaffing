namespace PaymentGatewayClient.Model
{
    public class SaveInvoicePaymentRequest
    {
        public int InvoiceId { get; set; }
        public string CoinCode { get; set; }
        public string Network { get; set; }
    }
}
