using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicApi.Model
{
    public class ErrorResponse
    {
        public string Message { get; set; }
        public string DebuggingRequestId { get; set; }
    }
}
