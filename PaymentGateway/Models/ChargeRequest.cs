using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace PaymentGateway.Models
{
    public class ChargeRequestDto
    {
        public string ClientUuid { get; set; }
        public double Amount { get; set; }
        public string SourceCurrency { get; set; }
        public string DestCurrency { get; set; }
        //public string ReferrerAccountId { get; set; }
        public string Email { get; set; }
        //public string Dest { get; set; }
        public string FirstName { get; set; }
        public string City { get; set; }
        public string Phone { get; set; }
        public string Street1 { get; set; }
        public string Country { get; set; }
        //public string RedirectUrl { get; set; }
        //public string FailureRedirectUrl { get; set; }
        //public string PaymentMethod { get; set; }
        public string State { get; set; }
        public string PostalCode { get; set; }
        public string LastName { get; set; }
        //public List<string> LockFields { get; set; }
        public DebitCard Card { get; set; }
    }

    public class DebitCard
    {
        public string Number { get; set; }
        public string Year { get; set; }
        public string Month { get; set; }
        public string Cvv { get; set; }
    }
}