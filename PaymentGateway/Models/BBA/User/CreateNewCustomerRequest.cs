namespace PaymentGateway.Models.BBA.User
{
    public class CreateNewCustomerRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string EmailAddress { get; set; }
        public string SecretQuestionsID { get; set; }
        public string PhoneCountry { get; set; }
        public string PhoneNumber { get; set; }
        public string PhoneCarrierName { get; set; }
        public bool VerificationComplete { get; set; }
        public string CustomerPrefix { get; set; }
    }
}