using System.ComponentModel.DataAnnotations;

namespace PaymentGateway.Models
{
    public class ChargeRequest
    {
        [Required]
        public string ClientUuid { get; set; }

        [Required]
        public double Amount { get; set; }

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

    public class DebitCard
    {
        [Required]
        public string Number { get; set; }

        [Required]
        public string Year { get; set; }

        [Required]
        public string Month { get; set; }

        [Required]
        public string Cvv { get; set; }
    }
}