namespace PaymentGatewayClient.Model
{
    public class CreateChargeRequest
    {
        public double Amount { get; set; }
        public string Email { get; set; }
        public string FirstName { get; set; }
        public string City { get; set; }
        public string Phone { get; set; }
        public string Street1 { get; set; }
        public string Street2 { get; set; }
        public string Country { get; set; }
        public string State { get; set; }
        public string PostalCode { get; set; }
        public string LastName { get; set; }
        public DebitCard Card { get; set; }
    }
}
