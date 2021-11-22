namespace PaymentGatewayClient.Model
{
    public class InvoiceCurrency
    {
        public string CoinCode { get; set; }
        public string Network { get; set; }
        public string NetworkName { get; set; }
        public int ExpireInSeconds { get; set; }
        public string DepositAddress { get; set; }
        public double Amount { get; set; }
        public double AmountFormatted { get; set; }
    }
}