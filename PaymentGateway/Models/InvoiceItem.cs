using System.ComponentModel.DataAnnotations;

namespace PaymentGateway.Models
{
    public class InvoiceItem
    {
        [Required]
        public double Price { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Qty { get; set; }

        [Required]
        [StringLength(500, MinimumLength = 1)]
        public string Description { get; set; }

        [Required]
        [StringLength(500)]
        public string Note { get; set; }
    }
}