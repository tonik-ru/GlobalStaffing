using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace F2Pool.Model.Web
{
    public class LoadWalletResponse : BaseWebResponse
    {
        public WebWalletData data { get; set; }
    }

    public class WebWalletData
    {
        public string address { get; set; }
        public string address_desc { get; set; }
        public string await_address { get; set; }
        public string await_address_desc { get; set; }
    }

}
