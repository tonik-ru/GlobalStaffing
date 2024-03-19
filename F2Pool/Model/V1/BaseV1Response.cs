using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool.Model.V1
{
    public class BaseV1Response
    {
        public ErrorV1Response error { get; set; }
    }

    public class ErrorV1Response
    {
        public decimal code { get; set; }
        public string message { get; set; }
        public string help { get; set; }
    }
}
