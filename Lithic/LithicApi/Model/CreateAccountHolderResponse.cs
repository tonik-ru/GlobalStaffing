using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicApi.Model
{    public class CreateAccountHolderResponse
    {
        public string AccountToken { get; set; }
        public string Status { get; set; }
        public List<string> StatusReasons { get; set; }
        public string Token { get; set; }
    }
}
