using System.ComponentModel.DataAnnotations;

namespace PaymentGateway.Models
{
    public class SaveInvoicePaymentRequest
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int InvoiceId { get; set; }

        [Required]
        [StringLength(20, MinimumLength = 1)]
        public string CoinCode { get; set; }

        [Required]
        [StringLength(10, MinimumLength = 1)]
        public string Network { get; set; }
    }
}