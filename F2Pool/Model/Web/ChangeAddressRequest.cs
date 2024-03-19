using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool.Model.Web
{
    public class ChangeAddressRequest
    {
        public string account { get; set; }
        public string currency { get; set; }
        public string address { get; set; }
        public string address_desc { get; set; }
        public string two_factor_auth_code { get; set; }
    }
}
