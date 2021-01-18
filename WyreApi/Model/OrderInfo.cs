using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public partial class OrderInfo
    {
        public string Id { get; set; }
        [JsonConverter(typeof(EpochTimeConverter))]
        public DateTime CreatedAt { get; set; }
        public string Owner { get; set; }
        public string Status { get; set; }
        public string OrderType { get; set; }
        public double SourceAmount { get; set; }
        public double PurchaseAmount { get; set; }
        public string SourceCurrency { get; set; }
        public string DestCurrency { get; set; }
        public string TransferId { get; set; }
        public string Dest { get; set; }
        public string Email { get; set; }
        public bool AuthCodesRequested { get; set; }
        public string PaymentMethodName { get; set; }
        public string AccountId { get; set; }
        public string ErrorCategory { get; set; }
        public string ErrorCode { get; set; }
        public string ErrorMessage { get; set; }
    }
}