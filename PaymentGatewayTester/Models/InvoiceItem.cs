namespace PaymentGatewayTester.Models
{
    public class InvoiceItem
    {
        public double Price { get; set; }
        public int Qty { get; set; }
        public string Description { get; set; }
        public string Note { get; set; }

        public override string ToString()
        {
            return $"{Description}^${Price}^{Qty}^{Note}";
        }

        private int myVar;

        public int MyProperty
        {
            get { return myVar; }
            set { myVar = value; }
        }
    }
}
