using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SendWyreApi.Models
{
    public class ErrorResponse
    {
        public string errorCode { get; set; }
        public string exceptionId { get; set; }
        public string message { get; set; }
        public string type { get; set; }
    }
}
