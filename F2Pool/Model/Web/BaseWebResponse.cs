using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool.Model.Web
{
    public class BaseWebResponse
    {
        public string status { get; set; }
        public object reason { get; set; }
        public string ErrorReason => reason is ErrorReason eReason ? eReason?.error : reason?.ToString();
    }

    public class ErrorReason
    {
        public string error { get; set; }
    }
}
