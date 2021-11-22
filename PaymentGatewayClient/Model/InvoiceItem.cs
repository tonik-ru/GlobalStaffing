namespace PaymentGatewayClient.Model
{
    public class InvoiceItem
    {
        public double Price { get; set; }
        public int Qty { get; set; }
        public string Description { get; set; }
        public string Note { get; set; }
    }
}