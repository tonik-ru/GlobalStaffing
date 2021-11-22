using PaymentGateway.Extensions.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace PaymentGateway.Models
{
    public class SaveInvoiceRequest
    {
        [Required]
        [StringLength(50, MinimumLength = 1)]
        public string FirstName { get; set; }

        [StringLength(50)]
        public string LastName { get; set; }

        [StringLength(50)]
        public string Email { get; set; }

        [StringLength(50)]
        public string Phone { get; set; }

        [StringLength(50)]
        public string City { get; set; }

        [StringLength(50)]
        public string Street1 { get; set; }

        [StringLength(50)]
        public string Street2 { get; set; }

        [StringLength(50, MinimumLength = 1)]
        public string Country { get; set; }

        [StringLength(50, MinimumLength = 1)]
        public string State { get; set; }

        [StringLength(50, MinimumLength = 1)]
        public string PostalCode { get; set; }

        public DebitCard Card { get; set; }

        [Required]
        [ValidationDate]
        public DateTime DueDate { get; set; }

        [Required]
        [ValidationDate]
        public DateTime InvoiceDate { get; set; }

        [Required]
        [ValidationDate]
        public DateTime ExpirationDate { get; set; }

        [Required]
        public List<InvoiceItem> Items { get; set; }
    }
}