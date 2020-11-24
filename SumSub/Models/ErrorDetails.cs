using System;

namespace SumSub.Models
{
    public class ErrorDetails
    {
        public string Description { get; set; }
        public int Code { get; set; }
        public string CorrelationId { get; set; }
        public int ErrorCode { get; set; }
        public string ErrorName { get; set; }
    }
}
