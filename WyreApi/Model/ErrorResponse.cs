using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public partial class ErrorResponse
    {
        public string Language { get; set; }
        public string ErrorCode { get; set; }
        public string SubType { get; set; }
        public string CompositeType { get; set; }
        public string ExceptionId { get; set; }
        public string Message { get; set; }
        public string Type { get; set; }
        public bool Transient { get; set; }
    }
}
