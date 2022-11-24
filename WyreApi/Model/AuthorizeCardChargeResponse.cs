using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public class AuthorizeCardChargeResponse
    {
        public string WalletOrderId { get; set; }
        public bool Success { get; set; }
    }
}
