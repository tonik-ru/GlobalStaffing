using System.ComponentModel.DataAnnotations;
using GS = GlobalStaffing;

namespace PaymentGateway.Models.BBA.Invoices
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

        public GS.InvoiceV2 Invoice { get; set; }
    }
}