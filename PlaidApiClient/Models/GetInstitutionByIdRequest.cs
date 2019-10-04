using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PlaidApiClient.Models
{
    public class GetInstitutionByIdRequest
    {
        public string institution_id { get; set; }
        public string public_key { get; set; }
    }
}
