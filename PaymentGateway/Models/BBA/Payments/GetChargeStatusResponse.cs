using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using WyreApi.Model;

namespace PaymentGateway.Models.BBA.Payments
{
    public class GetChargeStatusResponse
    {
        public string Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Owner { get; set; }
        public string Status { get; set; }
        public string TransferId { get; set; }
        public string Dest { get; set; }
        public bool AuthCodesRequested { get; set; }
        public string ErrorCategory { get; set; }
        public string ErrorCode { get; set; }
        public string ErrorMessage { get; set; }
        public string TrackUrl { get; set; }
    }
}