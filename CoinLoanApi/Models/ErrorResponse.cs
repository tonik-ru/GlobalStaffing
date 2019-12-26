using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoinLoanApi.Models
{
    public class ErrorResponse
    {
        public Error error { get; set; }
    }

    public class Error
    {
        public string code { get; set; }
    }
}
