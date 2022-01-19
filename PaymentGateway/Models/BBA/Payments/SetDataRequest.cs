using System.ComponentModel.DataAnnotations;

namespace PaymentGateway.Models.BBA.Payments
{
    public class SetDataRequest
    {
        [Required]
        public string Email { get; set; }

        [Required]
        public string FirstName { get; set; }

        [Required]
        public string City { get; set; }

        [Required]
        public string Phone { get; set; }

        [Required]
        public string Street1 { get; set; }

        public string Street2 { get; set; }

        [Required]
        public string Country { get; set; }

        [Required]
        public string State { get; set; }

        [Required]
        public string PostalCode { get; set; }

        [Required]
        public string LastName { get; set; }

        [Required]
        public DebitCard Card { get; set; }
    }
}