using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PlaidApiClient.Models
{
    public class ListInstitutionsRequest : RequestWithAuth
    {
        public int count { get; set; }
        public int offset { get; set; }
        //public object options { get; set; }
    }
}
